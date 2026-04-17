using EvergineViewport.MAUI.Models;
using Microsoft.Data.Sqlite;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Channels;

namespace EvergineViewport.MAUI.Services
{
    public sealed class PatientPipelineResults
    {
        public string? GenerateIsosurfacesPath { get; set; }
        public string? LoadSurfacesPath { get; set; }
        public string? GenerateRegionalSubchondralBonePath { get; set; }
        public string? InitialCartilageProjectionPath { get; set; }
        public string? CartilageSmoothingPath { get; set; }
        public string? PelvisAlignmentPath { get; set; }
        public string? FemurAlignmentPath { get; set; }
        public string? PaoCutPath { get; set; }
        public string? DeaRunPath { get; set; }
        public string? OverExposurePath { get; set; }
    }

    public class PatientManager
    {
        private static readonly Lazy<PatientManager> _lazy = new(() => new PatientManager());
        public static PatientManager Instance => _lazy.Value;

        private readonly object _stateLock = new();
        private readonly Channel<PipelineCommandRequest> _commandQueue = Channel.CreateUnbounded<PipelineCommandRequest>();
        private readonly ConcurrentDictionary<int, CancellationTokenSource> _sessionCancellationSources = new();
        private readonly string _dbPath;

        private static readonly IReadOnlyDictionary<string, string> _actionToColumnMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["GenerateIsosurfaces"] = "generate_isosurfaces_path",
            ["LoadSurfaces"] = "load_surfaces_path",
            ["GenerateRegionalSubchondralBone"] = "generate_regional_subchondral_bone_path",
            ["InitialCartilageProjection"] = "initial_cartilage_projection_path",
            ["CartilageSmoothing"] = "cartilage_smoothing_path",
            ["PelvisAlignment"] = "pelvis_alignment_path",
            ["FemurAlignment"] = "femur_alignment_path",
            ["PAO_Cut"] = "pao_cut_path",
            ["DEARun"] = "dea_run_path",
            ["OverExposure"] = "over_exposure_path",
        };

        public ObservableCollection<PatientModel> Patients { get; } = new();

        private PatientModel? _activePatient;
        public PatientModel? ActivePatient
        {
            get { lock (_stateLock) return _activePatient; }
            set { lock (_stateLock) _activePatient = value; }
        }

        private SessionModel? _activeSession;
        public SessionModel? ActiveSession
        {
            get { lock (_stateLock) return _activeSession; }
            set { lock (_stateLock) _activeSession = value; }
        }

        private PatientManager()
        {
            _dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "team5_patients.db");
            InitializeDatabase();
            LoadPatientsFromDatabase();
            _ = Task.Run(ProcessQueueAsync);
        }

        public static void DebugDependencies()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            System.Diagnostics.Debug.WriteLine($"[NATIVE] Base Directory: {basePath}");
            string[] libs = { "Run_DEALib.dll", "MlCore.dll", "CpCore.dll" };

            foreach (var lib in libs)
            {
                string path = Path.Combine(basePath, lib);
                bool exists = File.Exists(path);
                System.Diagnostics.Debug.WriteLine($"[NATIVE] Checking {lib}: {(exists ? "FOUND" : "MISSING")} at {path}");

                if (exists && !NativeLibrary.TryLoad(path, out _))
                {
                    System.Diagnostics.Debug.WriteLine($"[NATIVE] FAILED: Could not load {lib}. A dependency is missing.");
                }
            }
        }

        public PatientModel CreatePatient(string name, string mrn)
        {
            int id = Native.Native_CreatePatient(name, mrn);
            var newPatient = new PatientModel { Id = id, Name = name, MRN = mrn };
            Patients.Add(newPatient);
            ActivePatient = newPatient;

            SavePatientToDatabase(newPatient);
            CreateSession(id, "Initial Session");
            EnsurePipelineStateRow(id, "LoadSurfaces");
            return newPatient;
        }

        public SessionModel CreateSession(int patientId, string sessionName)
        {
            int id = Native.Native_CreateSession(patientId, sessionName);
            var session = new SessionModel { Id = id, Name = sessionName };

            var patient = Patients.FirstOrDefault(p => p.Id == patientId);
            patient?.Sessions.Add(session);
            ActiveSession = session;
            if (patient != null)
            {
                ActivePatient = patient;
            }

            SaveSessionToDatabase(patientId, session);
            return session;
        }

        public MeshModel? ImportMesh(string name, string filePath)
        {
            var targetSession = ActiveSession;
            if (targetSession == null)
            {
                return null;
            }

            int id = Native.Native_AddMesh(targetSession.Id, name, filePath);
            var mesh = new MeshModel
            {
                Id = id,
                Name = name,
                FilePath = filePath
            };

            targetSession.Meshes.Add(mesh);
            return mesh;
        }

        public async Task<PipelineStepResult> QueuePipelineActions(
            SessionModel session,
            string stepName,
            IReadOnlyList<string> actions,
            DEAInputModel? inputs = null,
            CancellationToken cancellationToken = default)
        {
            if (session == null)
            {
                return PipelineStepResult.Create(stepName, false, -1, "Active session is required.");
            }

            var request = new PipelineCommandRequest(session, stepName, actions, inputs, cancellationToken);
            await _commandQueue.Writer.WriteAsync(request, cancellationToken);
            return await request.Completion.Task;
        }

        public async Task<PipelineStepResult> RunComputeDEA(SessionModel session, DEAInputModel inputs, CancellationToken cancellationToken = default)
        {
            return await QueuePipelineActions(
                session,
                "Run DEA",
                new[] { "DEARun" },
                inputs,
                cancellationToken);
        }

        public Task CancelSessionWorkAsync(int sessionId)
        {
            if (_sessionCancellationSources.TryGetValue(sessionId, out var cts))
            {
                cts.Cancel();
            }

            _ = Task.Run(() => Native.Native_CancelSessionAction(sessionId));
            return Task.CompletedTask;
        }

        public void UpdateMeshTransform(MeshModel mesh, Matrix4x4 newTransform)
        {
            mesh.Transform = newTransform;

            float[] mat = new float[]
            {
                newTransform.M11, newTransform.M12, newTransform.M13, newTransform.M14,
                newTransform.M21, newTransform.M22, newTransform.M23, newTransform.M24,
                newTransform.M31, newTransform.M32, newTransform.M33, newTransform.M34,
                newTransform.M41, newTransform.M42, newTransform.M43, newTransform.M44
            };

            Native.Native_UpdateTransform(mesh.Id, mat);
        }

        public async Task<PipelineStepResult> InitializeSessionInMatlab(SessionModel session)
        {
            if (session == null)
            {
                return PipelineStepResult.Create("InitializeSessionInMatlab", false, -1, "Active session is required.");
            }

            int nativeCode = await Task.Run(() => Native.Native_InitializeSession(CreateSessionData(session)));
            return BuildActionResult("InitializeSessionInMatlab", nativeCode);
        }

        private async Task ProcessQueueAsync()
        {
            await foreach (var request in _commandQueue.Reader.ReadAllAsync())
            {
                var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(request.ExternalCancellationToken);
                _sessionCancellationSources[request.Session.Id] = linkedCts;

                try
                {
                    if (request.Inputs != null)
                    {
                        request.Session.DEAInput = request.Inputs;
                    }

                    request.Session.CaseName = ActivePatient?.Name ?? request.Session.CaseName;
                    if (string.IsNullOrWhiteSpace(request.Session.WorkingFolder))
                    {
                        request.Session.WorkingFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    }

                    var initResult = await InitializeSessionInMatlab(request.Session);
                    if (!initResult.Success)
                    {
                        request.Completion.TrySetResult(initResult);
                        continue;
                    }

                    UpdateCurrentStep(request.Session, request.StepName);

                    PipelineStepResult lastResult = PipelineStepResult.Create(request.StepName, true, 0, "Queued actions completed.");
                    foreach (var action in request.Actions)
                    {
                        linkedCts.Token.ThrowIfCancellationRequested();
                        lastResult = await RunHipProcessActionInternal(request.Session, action, linkedCts.Token);
                        if (!lastResult.Success)
                        {
                            break;
                        }
                    }

                    request.Completion.TrySetResult(lastResult);
                }
                catch (OperationCanceledException)
                {
                    request.Completion.TrySetResult(PipelineStepResult.Create(
                        request.StepName,
                        false,
                        -2,
                        "Operation cancelled.",
                        isCancelled: true));
                }
                catch (Exception ex)
                {
                    request.Completion.TrySetResult(PipelineStepResult.Create(request.StepName, false, -1, ex.Message));
                }
                finally
                {
                    _sessionCancellationSources.TryRemove(request.Session.Id, out _);
                }
            }
        }

        private async Task<PipelineStepResult> RunHipProcessActionInternal(SessionModel session, string action, CancellationToken cancellationToken)
        {
            int syncCode = await Task.Run(() => Native.Native_UpdateSession(CreateSessionData(session)), cancellationToken);
            if (syncCode != 0)
            {
                return PipelineStepResult.Create(
                    action,
                    false,
                    syncCode,
                    $"Failed to sync session data before action '{action}'.");
            }

            int actionCode = await Task.Run(() => Native.Native_RunHipProcessAction(session.Id, action), cancellationToken);
            if (actionCode != 0)
            {
                return BuildActionResult(action, actionCode);
            }

            string outputPath = GetDefaultOutputPath(session, action);
            PersistActionResult(session, action, outputPath);
            UpdateCurrentStep(session, action);

            return BuildActionResult(action, actionCode, outputPath);
        }

        private static PipelineStepResult BuildActionResult(string action, int nativeCode, string? outputPath = null)
        {
            bool success = nativeCode == 0;
            string message = success
                ? $"Action '{action}' completed successfully."
                : $"Action '{action}' failed with native return code {nativeCode}.";

            return PipelineStepResult.Create(action, success, nativeCode, message, outputPath);
        }

        private SessionData CreateSessionData(SessionModel session)
        {
            return new SessionData
            {
                SessionId = session.Id,
                WorkingFolder = session.WorkingFolder,
                CaseName = session.CaseName,
                Laterality = session.Laterality,
                PreOpOrPostOp = session.PreOpOrPostOp,
                BodyWeight = session.DEAInput.BodyWeight,
                APSpring = session.DEAInput.APSpring,
                MLSpring = session.DEAInput.MLSpring,
                Tolerance = session.DEAInput.Tolerance,
                Iterations = session.DEAInput.Iterations,
                GaitParams = session.DEAInput.GaitParams
            };
        }

        private void InitializeDatabase()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                CREATE TABLE IF NOT EXISTS patients(
                    id INTEGER PRIMARY KEY,
                    name TEXT NOT NULL,
                    mrn TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS sessions(
                    id INTEGER PRIMARY KEY,
                    patient_id INTEGER NOT NULL,
                    name TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS patient_pipeline_state(
                    patient_id INTEGER PRIMARY KEY,
                    current_step TEXT NOT NULL,
                    generate_isosurfaces_path TEXT,
                    load_surfaces_path TEXT,
                    generate_regional_subchondral_bone_path TEXT,
                    initial_cartilage_projection_path TEXT,
                    cartilage_smoothing_path TEXT,
                    pelvis_alignment_path TEXT,
                    femur_alignment_path TEXT,
                    pao_cut_path TEXT,
                    dea_run_path TEXT,
                    over_exposure_path TEXT
                );
                """;
            command.ExecuteNonQuery();
        }

        private void LoadPatientsFromDatabase()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var sessionsByPatient = new Dictionary<int, List<SessionModel>>();
            using (var sessionsCommand = connection.CreateCommand())
            {
                sessionsCommand.CommandText = "SELECT id, patient_id, name FROM sessions ORDER BY id;";
                using var reader = sessionsCommand.ExecuteReader();
                while (reader.Read())
                {
                    int patientId = reader.GetInt32(1);
                    if (!sessionsByPatient.TryGetValue(patientId, out var sessions))
                    {
                        sessions = new List<SessionModel>();
                        sessionsByPatient[patientId] = sessions;
                    }

                    sessions.Add(new SessionModel
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(2)
                    });
                }
            }

            using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT p.id, p.name, p.mrn, COALESCE(ps.current_step, 'Not Started')
                FROM patients p
                LEFT JOIN patient_pipeline_state ps ON ps.patient_id = p.id
                ORDER BY p.id;
                """;

            using var patientReader = command.ExecuteReader();
            while (patientReader.Read())
            {
                int patientId = patientReader.GetInt32(0);
                var patient = new PatientModel
                {
                    Id = patientId,
                    Name = patientReader.GetString(1),
                    MRN = patientReader.GetString(2),
                    CurrentStep = patientReader.GetString(3)
                };

                if (sessionsByPatient.TryGetValue(patientId, out var sessions))
                {
                    foreach (var session in sessions)
                    {
                        patient.Sessions.Add(session);
                    }
                }

                Patients.Add(patient);
            }
        }

        private void SavePatientToDatabase(PatientModel patient)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT OR REPLACE INTO patients(id, name, mrn) VALUES ($id, $name, $mrn);";
            command.Parameters.AddWithValue("$id", patient.Id);
            command.Parameters.AddWithValue("$name", patient.Name);
            command.Parameters.AddWithValue("$mrn", patient.MRN);
            command.ExecuteNonQuery();
        }

        private void SaveSessionToDatabase(int patientId, SessionModel session)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT OR REPLACE INTO sessions(id, patient_id, name) VALUES ($id, $patientId, $name);";
            command.Parameters.AddWithValue("$id", session.Id);
            command.Parameters.AddWithValue("$patientId", patientId);
            command.Parameters.AddWithValue("$name", session.Name);
            command.ExecuteNonQuery();
        }

        private void EnsurePipelineStateRow(int patientId, string currentStep)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                INSERT INTO patient_pipeline_state(patient_id, current_step)
                VALUES ($patientId, $currentStep)
                ON CONFLICT(patient_id) DO UPDATE SET current_step = excluded.current_step;
                """;
            command.Parameters.AddWithValue("$patientId", patientId);
            command.Parameters.AddWithValue("$currentStep", currentStep);
            command.ExecuteNonQuery();
        }

        private void UpdateCurrentStep(SessionModel session, string currentStep)
        {
            var patient = Patients.FirstOrDefault(p => p.Sessions.Any(s => s.Id == session.Id));
            if (patient == null)
            {
                return;
            }

            patient.CurrentStep = currentStep;
            session.CurrentStep = currentStep;
            EnsurePipelineStateRow(patient.Id, currentStep);
        }

        private void PersistActionResult(SessionModel session, string action, string outputPath)
        {
            var patient = Patients.FirstOrDefault(p => p.Sessions.Any(s => s.Id == session.Id));
            if (patient == null)
            {
                return;
            }

            EnsurePipelineStateRow(patient.Id, action);
            if (!_actionToColumnMap.TryGetValue(action, out var column))
            {
                return;
            }

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"UPDATE patient_pipeline_state SET {column} = $outputPath, current_step = $currentStep WHERE patient_id = $patientId;";
            command.Parameters.AddWithValue("$outputPath", outputPath);
            command.Parameters.AddWithValue("$currentStep", action);
            command.Parameters.AddWithValue("$patientId", patient.Id);
            command.ExecuteNonQuery();
        }

        private static string GetDefaultOutputPath(SessionModel session, string action)
        {
            string root = string.IsNullOrWhiteSpace(session.WorkingFolder)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : session.WorkingFolder;

            string caseFolder = string.IsNullOrWhiteSpace(session.CaseName) ? "case" : session.CaseName;
            return Path.Combine(root, caseFolder, "PipelineResults", action);
        }

        private sealed class PipelineCommandRequest
        {
            public PipelineCommandRequest(
                SessionModel session,
                string stepName,
                IReadOnlyList<string> actions,
                DEAInputModel? inputs,
                CancellationToken cancellationToken)
            {
                Session = session;
                StepName = stepName;
                Actions = actions;
                Inputs = inputs;
                ExternalCancellationToken = cancellationToken;
            }

            public SessionModel Session { get; }
            public string StepName { get; }
            public IReadOnlyList<string> Actions { get; }
            public DEAInputModel? Inputs { get; }
            public CancellationToken ExternalCancellationToken { get; }
            public TaskCompletionSource<PipelineStepResult> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }
}

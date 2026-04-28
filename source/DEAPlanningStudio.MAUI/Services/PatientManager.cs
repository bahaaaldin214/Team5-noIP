using DEAPlanningStudio.MAUI.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Maui.ApplicationModel;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Channels;

namespace DEAPlanningStudio.MAUI.Services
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

    public sealed class SessionWorkflowState
    {
        public string CurrentStep { get; init; } = "Load Surfaces";
        public bool IsRunning { get; init; }
    }

    public class PatientManager
    {
        private static readonly Lazy<PatientManager> _lazy = new(() => new PatientManager());
        public static PatientManager Instance => _lazy.Value;

        private readonly object _stateLock = new();
        private readonly Channel<PipelineCommandRequest> _commandQueue = Channel.CreateUnbounded<PipelineCommandRequest>();
        private readonly ConcurrentDictionary<int, CancellationTokenSource> _sessionCancellationSources = new();
        private readonly ConcurrentDictionary<int, Task<PipelineStepResult>> _sessionRunningTasks = new();
        private readonly ConcurrentDictionary<int, string> _sessionRunningStepNames = new();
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
            _dbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Team5",
                "team5_patients.db");
            var dbDirectory = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrWhiteSpace(dbDirectory))
            {
                Directory.CreateDirectory(dbDirectory);
            }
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

        public PatientModel CreatePatient(string name, string mrn, double bodyWeightKg = 0)
        {
            int id = Native.Native_CreatePatient(name, mrn);
            var newPatient = new PatientModel { Id = id, Name = name, MRN = mrn, BodyWeight = bodyWeightKg };
            RunOnMainThread(() => Patients.Add(newPatient));
            ActivePatient = newPatient;

            SavePatientToDatabase(newPatient);
            CreateSession(id, "Initial Session");
            EnsurePipelineStateRow(id, "Not Started");
            return newPatient;
        }

        public SessionModel CreateSession(int patientId, string sessionName)
        {
            int id = Native.Native_CreateSession(patientId, sessionName);
            var session = new SessionModel { Id = id, Name = sessionName };

            var patient = Patients.FirstOrDefault(p => p.Id == patientId);
            if (patient != null)
            {
                RunOnMainThread(() => patient.Sessions.Add(session));
            }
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
            mesh.Id = SaveMeshToDatabase(targetSession.Id, mesh);
            return mesh;
        }

        public void ReplaceSessionMeshes(SessionModel? session, IReadOnlyList<(string Name, string FilePath)> meshes)
        {
            if (session == null)
            {
                return;
            }

            session.Meshes.Clear();
            DeleteSessionMeshesFromDatabase(session.Id);

            foreach (var mesh in meshes)
            {
                int nativeId = Native.Native_AddMesh(session.Id, mesh.Name, mesh.FilePath);
                var model = new MeshModel
                {
                    Id = nativeId,
                    Name = mesh.Name,
                    FilePath = mesh.FilePath
                };
                session.Meshes.Add(model);
                model.Id = SaveMeshToDatabase(session.Id, model);
            }
        }

        public void ClearSessionMeshes(SessionModel? session)
        {
            if (session == null)
            {
                return;
            }

            session.Meshes.Clear();
            DeleteSessionMeshesFromDatabase(session.Id);
        }

        public void ResetLoadSurfaceProgress(SessionModel? session)
        {
            if (session == null)
            {
                return;
            }

            var patient = Patients.FirstOrDefault(p => p.Sessions.Any(s => s.Id == session.Id));
            if (patient == null)
            {
                return;
            }

            patient.CurrentStep = "Not Started";
            session.CurrentStep = "Not Started";

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                UPDATE patient_pipeline_state
                SET current_step = 'Not Started',
                    is_running = 0,
                    generate_isosurfaces_path = NULL,
                    load_surfaces_path = NULL
                WHERE patient_id = $patientId;
                """;
            command.Parameters.AddWithValue("$patientId", patient.Id);
            command.ExecuteNonQuery();
        }

        public void UpdatePatient(PatientModel? patient, string name, string mrn, double bodyWeightKg)
        {
            if (patient == null || string.IsNullOrWhiteSpace(name) || bodyWeightKg <= 0)
            {
                return;
            }

            patient.Name = name.Trim();
            patient.MRN = (mrn ?? string.Empty).Trim();
            patient.BodyWeight = bodyWeightKg;
            SavePatientToDatabase(patient);

            foreach (var session in patient.Sessions)
            {
                session.CaseName = patient.Name;
                session.DEAInput.BodyWeight = patient.BodyWeight;
                _ = Task.Run(() => Native.Native_UpdateSession(CreateSessionData(session)));
            }
        }

        public void DeletePatient(PatientModel? patient)
        {
            if (patient == null)
            {
                return;
            }

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    """
                    DELETE FROM pipeline_step_results
                    WHERE session_id IN (SELECT id FROM sessions WHERE patient_id = $patientId);
                    """;
                command.Parameters.AddWithValue("$patientId", patient.Id);
                command.ExecuteNonQuery();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM meshes WHERE session_id IN (SELECT id FROM sessions WHERE patient_id = $patientId);";
                command.Parameters.AddWithValue("$patientId", patient.Id);
                command.ExecuteNonQuery();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM sessions WHERE patient_id = $patientId;";
                command.Parameters.AddWithValue("$patientId", patient.Id);
                command.ExecuteNonQuery();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM patient_pipeline_state WHERE patient_id = $patientId;";
                command.Parameters.AddWithValue("$patientId", patient.Id);
                command.ExecuteNonQuery();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM patients WHERE id = $patientId;";
                command.Parameters.AddWithValue("$patientId", patient.Id);
                command.ExecuteNonQuery();
            }

            RunOnMainThread(() => Patients.Remove(patient));
            if (ReferenceEquals(ActivePatient, patient))
            {
                ActivePatient = Patients.FirstOrDefault();
                ActiveSession = ActivePatient?.Sessions.FirstOrDefault();
            }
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

        public Task<PipelineStepResult> StartPipelineActionsInBackground(
            SessionModel? session,
            string stepName,
            IReadOnlyList<string> actions,
            DEAInputModel? inputs = null)
        {
            if (session == null)
            {
                return Task.FromResult(PipelineStepResult.Create(stepName, false, -1, "Active session is required."));
            }

            if (_sessionRunningTasks.TryGetValue(session.Id, out var activeTask))
            {
                return activeTask;
            }

            _sessionRunningStepNames[session.Id] = stepName;
            UpdateCurrentStep(session, stepName);
            SetSessionRunningState(session, true, stepName);

            var task = Task.Run(async () =>
            {
                try
                {
                    var result = await QueuePipelineActions(session, stepName, actions, inputs);
                    SavePipelineStepResult(session, result);
                    return result;
                }
                finally
                {
                    _sessionRunningTasks.TryRemove(session.Id, out _);
                    _sessionRunningStepNames.TryRemove(session.Id, out _);
                    SetSessionRunningState(session, false, null);
                }
            });

            _sessionRunningTasks[session.Id] = task;
            return task;
        }

        public SessionWorkflowState GetSessionWorkflowState(SessionModel? session)
        {
            if (session == null)
            {
                return new SessionWorkflowState();
            }

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT current_step, is_running, load_surfaces_path
                FROM patient_pipeline_state
                WHERE patient_id = (
                    SELECT patient_id FROM sessions WHERE id = $sessionId
                );
                """;
            command.Parameters.AddWithValue("$sessionId", session.Id);
            using var reader = command.ExecuteReader();

            if (!reader.Read())
            {
                return new SessionWorkflowState();
            }

            string currentStep = reader.GetString(0);
            bool isRunning = reader.GetInt32(1) == 1;
            bool hasLoadSurfacesPath = !reader.IsDBNull(2) && !string.IsNullOrWhiteSpace(reader.GetString(2));

            // Legacy rows used "LoadSurfaces" as the initial value before step 0 actually ran.
            if (!isRunning
                && currentStep.Equals("LoadSurfaces", StringComparison.OrdinalIgnoreCase)
                && !hasLoadSurfacesPath)
            {
                currentStep = "Not Started";
            }

            return new SessionWorkflowState
            {
                CurrentStep = currentStep,
                IsRunning = isRunning
            };
        }

        public bool IsSessionRunning(SessionModel? session)
        {
            return session != null && _sessionRunningTasks.ContainsKey(session.Id);
        }

        public string? GetRunningStepName(SessionModel? session)
        {
            if (session == null)
            {
                return null;
            }

            _sessionRunningStepNames.TryGetValue(session.Id, out var stepName);
            return stepName;
        }

        public void UpdateSessionCurrentStep(SessionModel? session, string stepName)
        {
            if (session == null || string.IsNullOrWhiteSpace(stepName))
            {
                return;
            }

            UpdateCurrentStep(session, stepName);
        }

        public void UpdatePatientBodyWeight(PatientModel? patient, double bodyWeightKg)
        {
            if (patient == null || bodyWeightKg <= 0)
            {
                return;
            }

            patient.BodyWeight = bodyWeightKg;
            SavePatientToDatabase(patient);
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
                var syncFailure = PipelineStepResult.Create(
                    action,
                    false,
                    syncCode,
                    $"Failed to sync session data before action '{action}'.");
                SavePipelineStepResult(session, syncFailure);
                return syncFailure;
            }

            int actionCode = await Task.Run(() => Native.Native_RunHipProcessAction(session.Id, action), cancellationToken);
            if (actionCode != 0)
            {
                var failedResult = BuildActionResult(action, actionCode);
                SavePipelineStepResult(session, failedResult);
                return failedResult;
            }

            string outputPath = GetDefaultOutputPath(session, action);
            PersistActionResult(session, action, outputPath);
            UpdateCurrentStep(session, action);
            var successResult = BuildActionResult(action, actionCode, outputPath);
            SavePipelineStepResult(session, successResult);
            return successResult;
        }

        private static PipelineStepResult BuildActionResult(string action, int nativeCode, string? outputPath = null)
        {
            bool success = nativeCode == 0;
            string message = success
                ? $"Action '{action}' completed successfully."
                : $"Action '{action}' failed with native return code {nativeCode}. Details: {Native.GetLastErrorMessage()}";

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
                    mrn TEXT NOT NULL,
                    body_weight REAL NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS sessions(
                    id INTEGER PRIMARY KEY,
                    patient_id INTEGER NOT NULL,
                    name TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS meshes(
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id INTEGER NOT NULL,
                    name TEXT NOT NULL,
                    path TEXT NOT NULL,
                    is_visible INTEGER NOT NULL DEFAULT 1,
                    center_x REAL NOT NULL DEFAULT 0,
                    center_y REAL NOT NULL DEFAULT 0,
                    center_z REAL NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS patient_pipeline_state(
                    patient_id INTEGER PRIMARY KEY,
                    current_step TEXT NOT NULL,
                    is_running INTEGER NOT NULL DEFAULT 0,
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

                CREATE TABLE IF NOT EXISTS pipeline_step_results(
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id INTEGER NOT NULL,
                    step_name TEXT NOT NULL,
                    success INTEGER NOT NULL,
                    native_code INTEGER NOT NULL,
                    message TEXT NOT NULL,
                    output_path TEXT,
                    completed_at_utc TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();

            using var migrationCommand = connection.CreateCommand();
            migrationCommand.CommandText =
                """
                ALTER TABLE patients ADD COLUMN body_weight REAL NOT NULL DEFAULT 0;
                """;
            try
            {
                migrationCommand.ExecuteNonQuery();
            }
            catch (SqliteException)
            {
                // Column already exists.
            }

            using var runningFlagCommand = connection.CreateCommand();
            runningFlagCommand.CommandText =
                """
                ALTER TABLE patient_pipeline_state ADD COLUMN is_running INTEGER NOT NULL DEFAULT 0;
                """;
            try
            {
                runningFlagCommand.ExecuteNonQuery();
            }
            catch (SqliteException)
            {
                // Column already exists.
            }

            // --- MIGRATION: Add missing columns to meshes table ---
            string[] meshColumns = {
                "ALTER TABLE meshes ADD COLUMN is_visible INTEGER NOT NULL DEFAULT 1;",
                "ALTER TABLE meshes ADD COLUMN center_x REAL NOT NULL DEFAULT 0;",
                "ALTER TABLE meshes ADD COLUMN center_y REAL NOT NULL DEFAULT 0;",
                "ALTER TABLE meshes ADD COLUMN center_z REAL NOT NULL DEFAULT 0;"
            };

            foreach (var sql in meshColumns)
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = sql;
                try { cmd.ExecuteNonQuery(); }
                catch (SqliteException) { /* Column likely already exists */ }
            }

            // --- MIGRATION: Add missing columns to sessions table ---
            string[] sessionColumns = {
                "ALTER TABLE sessions ADD COLUMN working_folder TEXT;",
                "ALTER TABLE sessions ADD COLUMN case_name TEXT;",
                "ALTER TABLE sessions ADD COLUMN laterality INTEGER NOT NULL DEFAULT 1;",
                "ALTER TABLE sessions ADD COLUMN preop_postop INTEGER NOT NULL DEFAULT 1;"
            };

            foreach (var sql in sessionColumns)
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = sql;
                try { cmd.ExecuteNonQuery(); }
                catch (SqliteException) { /* Column likely already exists */ }
            }
        }

        private void LoadPatientsFromDatabase()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var sessionsByPatient = new Dictionary<int, List<SessionModel>>();
            var sessionsById = new Dictionary<int, SessionModel>();
            using (var sessionsCommand = connection.CreateCommand())
            {
                sessionsCommand.CommandText = "SELECT id, patient_id, name, working_folder, case_name, laterality, preop_postop FROM sessions ORDER BY id;";
                using var reader = sessionsCommand.ExecuteReader();
                while (reader.Read())
                {
                    int patientId = reader.GetInt32(1);
                    if (!sessionsByPatient.TryGetValue(patientId, out var sessions))
                    {
                        sessions = new List<SessionModel>();
                        sessionsByPatient[patientId] = sessions;
                    }

                    var session = new SessionModel
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(2),
                        WorkingFolder = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        CaseName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                        Laterality = reader.IsDBNull(5) ? 1 : reader.GetInt32(5),
                        PreOpOrPostOp = reader.IsDBNull(6) ? 1 : reader.GetInt32(6)
                    };
                    sessions.Add(session);
                    sessionsById[session.Id] = session;
                }
            }

            using (var meshesCommand = connection.CreateCommand())
            {
                meshesCommand.CommandText = "SELECT id, session_id, name, path, is_visible, center_x, center_y, center_z FROM meshes ORDER BY id;";
                using var reader = meshesCommand.ExecuteReader();
                while (reader.Read())
                {
                    int sessionId = reader.GetInt32(1);
                    if (!sessionsById.TryGetValue(sessionId, out var session))
                    {
                        continue;
                    }

                    session.Meshes.Add(new MeshModel
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(2),
                        FilePath = reader.GetString(3),
                        IsVisible = reader.GetInt32(4) != 0,
                        Center = new Vector3(reader.GetFloat(5), reader.GetFloat(6), reader.GetFloat(7))
                    });
                }
            }

            using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT p.id, p.name, p.mrn, COALESCE(p.body_weight, 0), COALESCE(ps.current_step, 'Not Started')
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
                    BodyWeight = patientReader.GetDouble(3),
                    CurrentStep = patientReader.GetString(4)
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
            command.CommandText = "INSERT OR REPLACE INTO patients(id, name, mrn, body_weight) VALUES ($id, $name, $mrn, $bodyWeight);";
            command.Parameters.AddWithValue("$id", patient.Id);
            command.Parameters.AddWithValue("$name", patient.Name);
            command.Parameters.AddWithValue("$mrn", patient.MRN);
            command.Parameters.AddWithValue("$bodyWeight", patient.BodyWeight);
            command.ExecuteNonQuery();
        }

        public void UpdateSessionMetadata(SessionModel session)
        {
            if (session == null) return;

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = 
                """
                UPDATE sessions 
                SET working_folder = $folder, 
                    case_name = $caseName, 
                    laterality = $laterality, 
                    preop_postop = $preop 
                WHERE id = $id;
                """;
            command.Parameters.AddWithValue("$folder", session.WorkingFolder ?? "");
            command.Parameters.AddWithValue("$caseName", session.CaseName ?? "");
            command.Parameters.AddWithValue("$laterality", session.Laterality);
            command.Parameters.AddWithValue("$preop", session.PreOpOrPostOp);
            command.Parameters.AddWithValue("$id", session.Id);
            command.ExecuteNonQuery();

            // Sync with Native Core
            _ = Task.Run(() => Native.Native_UpdateSession(CreateSessionData(session)));
        }

        private void SaveSessionToDatabase(int patientId, SessionModel session)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = 
                """
                INSERT OR REPLACE INTO sessions(id, patient_id, name, working_folder, case_name, laterality, preop_postop) 
                VALUES ($id, $patientId, $name, $folder, $caseName, $laterality, $preop);
                """;
            command.Parameters.AddWithValue("$id", session.Id);
            command.Parameters.AddWithValue("$patientId", patientId);
            command.Parameters.AddWithValue("$name", session.Name);
            command.Parameters.AddWithValue("$folder", session.WorkingFolder ?? "");
            command.Parameters.AddWithValue("$caseName", session.CaseName ?? "");
            command.Parameters.AddWithValue("$laterality", session.Laterality);
            command.Parameters.AddWithValue("$preop", session.PreOpOrPostOp);
            command.ExecuteNonQuery();
        }

        private int SaveMeshToDatabase(int sessionId, MeshModel mesh)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var insertCommand = connection.CreateCommand();
            insertCommand.CommandText = 
                """
                INSERT INTO meshes(session_id, name, path, is_visible, center_x, center_y, center_z) 
                VALUES ($sessionId, $name, $path, $isVisible, $centerX, $centerY, $centerZ);
                """;
            insertCommand.Parameters.AddWithValue("$sessionId", sessionId);
            insertCommand.Parameters.AddWithValue("$name", mesh.Name);
            insertCommand.Parameters.AddWithValue("$path", mesh.FilePath);
            insertCommand.Parameters.AddWithValue("$isVisible", mesh.IsVisible ? 1 : 0);
            insertCommand.Parameters.AddWithValue("$centerX", mesh.Center.X);
            insertCommand.Parameters.AddWithValue("$centerY", mesh.Center.Y);
            insertCommand.Parameters.AddWithValue("$centerZ", mesh.Center.Z);
            insertCommand.ExecuteNonQuery();

            using var rowIdCommand = connection.CreateCommand();
            rowIdCommand.CommandText = "SELECT last_insert_rowid();";
            object? scalar = rowIdCommand.ExecuteScalar();
            return scalar is long rowId ? (int)rowId : 0;
        }

        public void UpdateMeshProperties(MeshModel mesh)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = 
                """
                UPDATE meshes 
                SET is_visible = $isVisible, 
                    center_x = $centerX, 
                    center_y = $centerY, 
                    center_z = $centerZ 
                WHERE id = $id;
                """;
            command.Parameters.AddWithValue("$isVisible", mesh.IsVisible ? 1 : 0);
            command.Parameters.AddWithValue("$centerX", mesh.Center.X);
            command.Parameters.AddWithValue("$centerY", mesh.Center.Y);
            command.Parameters.AddWithValue("$centerZ", mesh.Center.Z);
            command.Parameters.AddWithValue("$id", mesh.Id);
            command.ExecuteNonQuery();
        }

        public void UpdateMeshPath(MeshModel mesh)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                UPDATE meshes
                SET path = $path
                WHERE id = $id;
                """;
            command.Parameters.AddWithValue("$path", mesh.FilePath);
            command.Parameters.AddWithValue("$id", mesh.Id);
            command.ExecuteNonQuery();
        }

        private void DeleteSessionMeshesFromDatabase(int sessionId)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM meshes WHERE session_id = $sessionId;";
            command.Parameters.AddWithValue("$sessionId", sessionId);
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

        private void SavePipelineStepResult(SessionModel session, PipelineStepResult result)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                INSERT INTO pipeline_step_results(
                    session_id, step_name, success, native_code, message, output_path, completed_at_utc
                ) VALUES (
                    $sessionId, $stepName, $success, $nativeCode, $message, $outputPath, $completedAtUtc
                );
                """;
            command.Parameters.AddWithValue("$sessionId", session.Id);
            command.Parameters.AddWithValue("$stepName", result.StepName);
            command.Parameters.AddWithValue("$success", result.Success ? 1 : 0);
            command.Parameters.AddWithValue("$nativeCode", result.NativeCode);
            command.Parameters.AddWithValue("$message", result.Message);
            command.Parameters.AddWithValue("$outputPath", (object?)result.OutputPath ?? DBNull.Value);
            command.Parameters.AddWithValue("$completedAtUtc", DateTime.UtcNow.ToString("O"));
            command.ExecuteNonQuery();
        }

        public string GetSessionDEAOutputJson(SessionModel session)
        {
            if (session == null)
            {
                return string.Empty;
            }

            return Native.TryGetSessionDEAOutputJson(session.Id);
        }

        public string GetSessionPropertyJson(SessionModel session, string propertyName)
        {
            if (session == null || string.IsNullOrWhiteSpace(propertyName))
            {
                return string.Empty;
            }

            return Native.TryGetSessionPropertyJson(session.Id, propertyName);
        }

        private void SetSessionRunningState(SessionModel session, bool isRunning, string? stepName)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                UPDATE patient_pipeline_state
                SET is_running = $isRunning,
                    current_step = COALESCE($stepName, current_step)
                WHERE patient_id = (
                    SELECT patient_id FROM sessions WHERE id = $sessionId
                );
                """;
            command.Parameters.AddWithValue("$isRunning", isRunning ? 1 : 0);
            command.Parameters.AddWithValue("$stepName", (object?)stepName ?? DBNull.Value);
            command.Parameters.AddWithValue("$sessionId", session.Id);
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

        private static void RunOnMainThread(Action action)
        {
            if (MainThread.IsMainThread)
            {
                action();
                return;
            }

            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    action();
                    tcs.TrySetResult(true);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            });

            tcs.Task.GetAwaiter().GetResult();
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


using EvergineViewport.MAUI.Models;
using Microsoft.Maui.ApplicationModel; // Required for MainThread
using System.Collections.ObjectModel;
using System.Numerics;
using System.Runtime.InteropServices;

namespace EvergineViewport.MAUI.Services
{
    // The "Brain" of the application - Now Thread Safe
    public class PatientManager
    {
        // Thread-Safe Singleton using Lazy<T>
        private static readonly Lazy<PatientManager> _lazy = new(() => new PatientManager());
        public static PatientManager Instance => _lazy.Value;

        // Lock object for internal state synchronization
        private readonly object _stateLock = new();

        public ObservableCollection<PatientModel> Patients { get; private set; } = new();

        private PatientModel _activePatient;
        public PatientModel ActivePatient
        {
            get { lock (_stateLock) return _activePatient; }
            set { lock (_stateLock) _activePatient = value; }
        }

        private SessionModel _activeSession;
        public SessionModel ActiveSession
        {
            get { lock (_stateLock) return _activeSession; }
            set { lock (_stateLock) _activeSession = value; }
        }


        public static void DebugDependencies()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            System.Diagnostics.Debug.WriteLine($"[NATIVE] Base Directory: {basePath}");

            // List dependencies in order: Leaf -> Root
            // 1. Run_DEALib (Depends on MATLAB Runtime)
            // 2. MlCore (Depends on Run_DEALib)
            // 3. CpCore (Depends on MlCore)
            string[] libs = { "Run_DEALib.dll", "MlCore.dll", "CpCore.dll" };

            foreach (var lib in libs)
            {
                string path = System.IO.Path.Combine(basePath, lib);
                bool exists = System.IO.File.Exists(path);
                System.Diagnostics.Debug.WriteLine($"[NATIVE] Checking {lib}: {(exists ? "FOUND" : "MISSING")} at {path}");

                if (exists)
                {
                    // Try to load it explicitly to see if Windows accepts its dependencies
                    if (NativeLibrary.TryLoad(path, out IntPtr handle))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NATIVE] SUCCESS: Loaded {lib}");
                    }
                    else
                    {
                        // If this fails, it means a dependency OF this lib is missing (e.g., MATLAB Runtime)
                        System.Diagnostics.Debug.WriteLine($"[NATIVE] FAILED: Could not load {lib}. A dependency is missing.");

                        // If Run_DEALib fails, it's 100% the MATLAB Runtime path.
                    }
                }
            }
        }

        public PatientModel CreatePatient(string name, string mrn)
        {
            // 1. C++ Call (Thread-safe on C++ side)
            int id = Native.Native_CreatePatient(name, mrn);

            var newPatient = new PatientModel { Id = id, Name = name, MRN = mrn };

            // 2. State Update (Locked)
            lock (_stateLock)
            {
                _activePatient = newPatient;
            }

            // 3. UI Collection Update (Marshaled to Main Thread)
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Patients.Add(newPatient);
            });

            // Create default session
            CreateSession(id, "Initial Session");

            return newPatient;
        }

        public SessionModel CreateSession(int patientId, string sessionName)
        {
            int id = Native.Native_CreateSession(patientId, sessionName);
            var session = new SessionModel { Id = id, Name = sessionName };

            lock (_stateLock)
            {
                _activeSession = session;
            }

            // UI Update: Find patient and add session safely
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Note: We use the local 'patientId' to find the correct parent
                // to ensure we add to the right object even if ActivePatient changed.
                var patient = Patients.FirstOrDefault(p => p.Id == patientId);
                patient?.Sessions.Add(session);
            });

            return session;
        }

        public MeshModel ImportMesh(string name, string filePath)
        {
            SessionModel targetSession;

            lock (_stateLock)
            {
                if (_activeSession == null) return null;
                targetSession = _activeSession;
            }

            // 1. Register with C++ Core
            int id = Native.Native_AddMesh(targetSession.Id, name, filePath);

            // 2. Create C# Model
            var mesh = new MeshModel
            {
                Id = id,
                Name = name,
                FilePath = filePath
            };

            // 3. UI Update
            MainThread.BeginInvokeOnMainThread(() =>
            {
                targetSession.Meshes.Add(mesh);
            });

            return mesh;
        }

        public async Task<int> RunComputeDEA(
            SessionModel session,
            double bodyWeight,
            int gaitProfile,
            double apSpring,
            double mlSpring,
            double maxStep,
            int maxIterations,
            double tol,
            double epsilon)
        {
            return await Task.Run(() => {
                // Set all properties genericly on the session's DataModel
                Native.Native_SetSessionPropertyDouble(session.Id, "bodyWeight", bodyWeight);
                Native.Native_SetSessionPropertyDouble(session.Id, "gaitProfile", gaitProfile);
                Native.Native_SetSessionPropertyDouble(session.Id, "apSpring", apSpring);
                Native.Native_SetSessionPropertyDouble(session.Id, "mlSpring", mlSpring);
                Native.Native_SetSessionPropertyDouble(session.Id, "maxStep", maxStep);
                Native.Native_SetSessionPropertyDouble(session.Id, "maxIterations", maxIterations);
                Native.Native_SetSessionPropertyDouble(session.Id, "tol", tol);
                Native.Native_SetSessionPropertyDouble(session.Id, "epsilon", epsilon);

                // Now trigger the action
                return Native.Native_RunHipProcessAction(session.Id, "DEARun");
            });
        }

        public async Task<int> InitializeSessionInMatlab(SessionModel session, string workingFolder, string caseName, int laterality, int preOpPostOp)
        {
            return await Task.Run(() =>
                Native.Native_InitializeSession(session.Id, workingFolder, caseName, laterality, preOpPostOp));
        }

        public async Task<int> RunHipProcessAction(SessionModel session, string action)
        {
            return await Task.Run(() =>
                Native.Native_RunHipProcessAction(session.Id, action));
        }

        public void UpdateMeshTransform(MeshModel mesh, Matrix4x4 newTransform)
        {
            // Update local model
            // PropertyChanged events are usually safe to raise from any thread in modern bindings,
            // but for absolute safety in complex UI scenarios, we can dispatch.
            MainThread.BeginInvokeOnMainThread(() =>
            {
                mesh.Transform = newTransform;
            });

            // Flatten matrix for C++
            float[] mat = new float[] {
                newTransform.M11, newTransform.M12, newTransform.M13, newTransform.M14,
                newTransform.M21, newTransform.M22, newTransform.M23, newTransform.M24,
                newTransform.M31, newTransform.M32, newTransform.M33, newTransform.M34,
                newTransform.M41, newTransform.M42, newTransform.M43, newTransform.M44
            };

            // Native call is thread-safe on C++ side
            Native.Native_UpdateTransform(mesh.Id, mat);
        }

    }
}

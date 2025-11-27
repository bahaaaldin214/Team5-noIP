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

        public PatientModel CreatePatient(string name, string mrn)
        {
            // 1. C++ Call (Thread-safe on C++ side)
       
            NativeTest.pao_init(); 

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

        public async Task RunMakePatches(MeshModel mesh)
        {
            // Run on background thread to keep UI responsive
            await Task.Run(() =>
            {
                Native.Native_RunPipeline_MakePatches(mesh.Id);
            });
        }
    }
}
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EvergineViewport.MAUI.Models;
using EvergineViewport.MAUI.Services;
using System.Collections.ObjectModel;
using System.Numerics;

namespace EvergineViewport.MAUI.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private PatientModel currentPatient;

        [ObservableProperty]
        private MeshModel selectedMesh;

        public ObservableCollection<PatientModel> Patients => PatientManager.Instance.Patients;

        public MainViewModel()
        {
            currentPatient  = PatientManager.Instance.CreatePatient($"Patient {DateTime.Now:T}", $"MRN{DateTime.Now:yyyyMMddHHmmss}");
        }

        [RelayCommand]
        public async Task ImportStl()
        {
            try
            {
                var result = await FilePicker.Default.PickAsync();
                if (result != null)
                {
                    string path = result.FullPath;
                    string name = result.FileName;

                    // This calls C++ Core -> Data Manager -> Returns ID
                    var mesh = PatientManager.Instance.ImportMesh(name, path);

                    // Trigger your Evergine Loader logic here (visuals)
                    // EvergineService.LoadMesh(mesh);
                }
            }
            catch (Exception ex)
            {
                // Handle error
            }
        }

        [RelayCommand]
        public void CreateNewSession()
        {
            if (CurrentPatient != null)
            {
                PatientManager.Instance.CreateSession(CurrentPatient.Id, $"Session {DateTime.Now:g}");
            }
        }

        [RelayCommand]
        public async Task RunMatlabPipeline(DEAInputModel inputs)
        {
            if (ActiveSession != null)
            {
                // Update Session Model with user inputs before running
                ActiveSession.DEAInput = inputs;
                ActiveSession.WorkingFolder = "C:/Models"; // Default or from config
                ActiveSession.CaseName = CurrentPatient?.Name ?? "Unknown";

                // 1. Initialize (or Update) session in MATLAB
                await PatientManager.Instance.InitializeSessionInMatlab(ActiveSession);

                // 2. Run the DEA action
                await PatientManager.Instance.RunComputeDEA(ActiveSession);
            }
        }
        [RelayCommand]
        public async Task RunAction(string action)
        {
            if (ActiveSession != null)
            {
                await PatientManager.Instance.RunHipProcessAction(ActiveSession, action);
            }
        }

        public SessionModel ActiveSession => PatientManager.Instance.ActiveSession;

        // Call this from your Gizmo Behavior when user drags the object
        public void OnGizmoMoved(Matrix4x4 newTransform)
        {
            if (SelectedMesh != null)
            {
                PatientManager.Instance.UpdateMeshTransform(SelectedMesh, newTransform);
            }
        }
    }
}
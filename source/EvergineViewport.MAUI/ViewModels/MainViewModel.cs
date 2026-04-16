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
        public async Task<PipelineStepResult> RunMatlabPipeline(DEAInputModel inputs)
        {
<<<<<<< HEAD
            if (SelectedMesh != null)
            {
                // This executes the C++ -> MATLAB bridge
                //TODO: Replace the hardcoded values with actual logic to determine the parameters based on user input or mesh properties
                await PatientManager.Instance.RunComputeDEA(
                    PatientManager.Instance.ActiveSession,
                    inputs.BodyWeight,
                    inputs.GaitParams == "Harris" ? 1 : 0,
                    inputs.APSpring,
                    inputs.MLSpring,
                    inputs.MaxStep,
                    inputs.Iterations,
                    inputs.Tolerance,
                    inputs.Epsilon);
            }
=======
            return await RunMatlabPipelineWithCallbacks(inputs);
>>>>>>> main
        }

        public async Task<PipelineStepResult> RunMatlabPipelineWithCallbacks(
            DEAInputModel inputs,
            Action<PipelineStepResult>? onSuccess = null,
            Action<PipelineStepResult>? onFailure = null)
        {
            if (ActiveSession == null)
            {
                var noSessionResult = PipelineStepResult.Create(
                    stepName: "RunMatlabPipeline",
                    success: false,
                    nativeCode: -1,
                    message: "No active session is available.");
                onFailure?.Invoke(noSessionResult);
                return noSessionResult;
            }

            // Update Session Model with user inputs before running
            ActiveSession.DEAInput = inputs;
            ActiveSession.WorkingFolder = "C:/Models"; // Default or from config
            ActiveSession.CaseName = CurrentPatient?.Name ?? "Unknown";

            // 1. Initialize (or Update) session in MATLAB
            var initResult = await PatientManager.Instance.InitializeSessionInMatlab(ActiveSession);
            if (!initResult.Success)
            {
                onFailure?.Invoke(initResult);
                return initResult;
            }

            // 2. Run the DEA action
            var deaResult = await PatientManager.Instance.RunComputeDEA(ActiveSession);
            if (deaResult.Success)
            {
                onSuccess?.Invoke(deaResult);
            }
            else
            {
                onFailure?.Invoke(deaResult);
            }

            return deaResult;
        }
        [RelayCommand]
        public async Task<PipelineStepResult> RunAction(string action)
        {
            return await RunActionWithCallbacks(action);
        }

        public async Task<PipelineStepResult> RunActionWithCallbacks(
            string action,
            Action<PipelineStepResult>? onSuccess = null,
            Action<PipelineStepResult>? onFailure = null)
        {
            if (ActiveSession == null)
            {
                var noSessionResult = PipelineStepResult.Create(
                    stepName: action,
                    success: false,
                    nativeCode: -1,
                    message: "No active session is available.");
                onFailure?.Invoke(noSessionResult);
                return noSessionResult;
            }

            var result = await PatientManager.Instance.RunHipProcessAction(ActiveSession, action);
            if (result.Success)
            {
                onSuccess?.Invoke(result);
            }
            else
            {
                onFailure?.Invoke(result);
            }

            return result;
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

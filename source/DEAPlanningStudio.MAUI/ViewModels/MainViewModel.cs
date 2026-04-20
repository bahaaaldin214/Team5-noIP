using CommunityToolkit.Mvvm.ComponentModel;
using DEAPlanningStudio.MAUI.Models;
using DEAPlanningStudio.MAUI.Services;
using System.Collections.ObjectModel;
using System.Numerics;

namespace DEAPlanningStudio.MAUI.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private PatientModel? currentPatient;

        [ObservableProperty]
        private MeshModel? selectedMesh;

        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private string busyMessage = "Running process...";

        public ObservableCollection<PatientModel> Patients => PatientManager.Instance.Patients;

        public MainViewModel()
        {
            CurrentPatient = PatientManager.Instance.ActivePatient ?? Patients.FirstOrDefault();
        }

        public SessionModel? ActiveSession => PatientManager.Instance.ActiveSession;

        public async Task<PipelineStepResult> RunMatlabPipelineWithCallbacks(
            DEAInputModel inputs,
            Action<PipelineStepResult>? onSuccess = null,
            Action<PipelineStepResult>? onFailure = null)
        {
            if (ActiveSession == null)
            {
                var noSessionResult = PipelineStepResult.Create(
                    stepName: "Run DEA",
                    success: false,
                    nativeCode: -1,
                    message: "No active session is available.");
                onFailure?.Invoke(noSessionResult);
                return noSessionResult;
            }

            BusyMessage = "Running DEA...";
            IsBusy = true;
            try
            {
                var result = await PatientManager.Instance.RunComputeDEA(ActiveSession, inputs);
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
            finally
            {
                IsBusy = false;
            }
        }

        public async Task<PipelineStepResult> RunActionGroupWithCallbacks(
            string stepName,
            IReadOnlyList<string> actions,
            Action<PipelineStepResult>? onSuccess = null,
            Action<PipelineStepResult>? onFailure = null)
        {
            if (ActiveSession == null)
            {
                var noSessionResult = PipelineStepResult.Create(
                    stepName: stepName,
                    success: false,
                    nativeCode: -1,
                    message: "No active session is available.");
                onFailure?.Invoke(noSessionResult);
                return noSessionResult;
            }

            BusyMessage = $"Running {stepName}...";
            IsBusy = true;
            try
            {
                var result = await PatientManager.Instance.QueuePipelineActions(
                    ActiveSession,
                    stepName,
                    actions);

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
            finally
            {
                IsBusy = false;
            }
        }

        public Task CancelActiveSessionWork()
        {
            if (ActiveSession == null)
            {
                return Task.CompletedTask;
            }

            return PatientManager.Instance.CancelSessionWorkAsync(ActiveSession.Id);
        }

        public void OnGizmoMoved(Matrix4x4 newTransform)
        {
            if (SelectedMesh != null)
            {
                PatientManager.Instance.UpdateMeshTransform(SelectedMesh, newTransform);
            }
        }
    }
}


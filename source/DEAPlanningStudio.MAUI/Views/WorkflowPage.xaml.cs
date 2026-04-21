using CommunityToolkit.Maui;       // ShowPopupAsync extension method (PopupExtensions)
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Storage;
using DEAPlanningStudio;
using DEAPlanningStudio.MAUI.Models;
using DEAPlanningStudio.MAUI.Services;
using DEAPlanningStudio.MAUI.ViewModels;
using DEAPlanningStudio.MAUI.Views;
using Main.Config;
#if WINDOWS
using Main.WinUI;
#endif
using System.ComponentModel;

namespace Main
{
    public partial class WorkflowPage : ContentPage
    {
        #region Fields & Properties
        private readonly MyApplication evergineApplication;
        private readonly Dictionary<int, PropertyChangedEventHandler> _meshModelHandlers = new();

        private readonly List<PipelineCommandModel> _pipelineCommands;
        
        private MeshModel? _selectedMeshModel;
        private bool _isUpdatingMeshPropertiesUi;
        private bool _metadataCapturedInPicker;
        private bool _sceneReady;

        private readonly MainViewModel _viewModel;

        private SessionModel? ActiveSession => _viewModel.ActiveSession;
        #endregion

        #region Constructor & Lifecycle
        public WorkflowPage(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;

            _pipelineCommands = new List<PipelineCommandModel>
            {
                new("Load Surfaces", PickStl, undoAsync: UndoLoadSurfacesAsync, role: MeshRole.Pelvis),
                new("Session Metadata", Laterality),
                new("Cartilage Projection", CartProj, role: MeshRole.FemurCartilage),
                new("Alignment", Alignment),
                new("Cut PAO Fragment", CutPao),
                new("Run DEA", RunDea),
                new("Calculate Overexposures", CalcOverexpose),
                new("Regional Contact Stresses", RegionalContact),
            };

            // Link to Config
            foreach (var cmd in _pipelineCommands)
            {
                if (PipelineConfig.ActionStepMap.TryGetValue(cmd.StepName, out var state))
                {
                    cmd.ActionState = state;
                }
            }

            this.evergineApplication = new MyApplication();
            this.evergineApplication.SceneReady += OnSceneReady;
            this.evergineView.Application = this.evergineApplication;
            _viewModel.CurrentPatient = PatientManager.Instance.ActivePatient;
            
            RefreshMeshManagementPanel();
            RestorePipelinePosition();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await SyncWorkflowUiAndViewerAsync();
        }

        private async void OnBackToPatientsClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
        #endregion

        #region Scene & Sync Logic
        private async void OnSceneReady(object? sender, EventArgs e)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                _sceneReady = true;
                await SyncWorkflowUiAndViewerAsync();
            });
        }

        private async Task SyncWorkflowUiAndViewerAsync()
        {
            if (!_sceneReady) return;

            await LoadSessionMeshesIntoViewerAsync();
            RefreshMeshManagementPanel();
            UpdateSelectedMeshDetails();
            RestorePipelinePosition();
        }
        #endregion

        #region Step 0 — Load Surfaces
        private async void OnPickStlClicked(object sender, EventArgs e)
        {
            if (ActiveSession == null) return;

            try
            {
                if (PatientManager.Instance.ActivePatient == null)
                {
                    string patientName = await DisplayPromptAsync(
                        title:       "New Patient",
                        message:     "Enter a name or ID for this patient:",
                        accept:      "OK",
                        cancel:      "Cancel",
                        placeholder: "e.g. Patient_001");

                    if (string.IsNullOrWhiteSpace(patientName))
                    {
                        await DisplayAlert("Patient Required", "A patient name is required.", "OK");
                        return;
                    }

                    try { PatientManager.Instance.CreatePatient(patientName, mrn: ""); }
                    catch (Exception ex) { Console.WriteLine($"[NATIVE ERROR] {ex.Message}"); }
                }

                var folderResult = await FolderPicker.Default.PickAsync(CancellationToken.None);
                if (!folderResult.IsSuccessful) return;

                string directoryPath = folderResult.Folder.Path;
                string[] stlFiles = Directory.GetFiles(directoryPath, "*.stl", SearchOption.TopDirectoryOnly);

                if (stlFiles.Length == 0)
                {
                    await DisplayAlert("No Files", "The selected folder contains no .stl files.", "OK");
                    return;
                }

                var assignmentPopup = new StlDirectoryPickerPopup(directoryPath, stlFiles);
                var rawResult = await this.ShowPopupAsync(assignmentPopup);
                var pickerResult = rawResult as PickerResult ?? assignmentPopup.Result;

                if (pickerResult == null) return;

                ActiveSession.Laterality = pickerResult.IsLeftSide ? 1 : 2;
                ActiveSession.PreOpOrPostOp = pickerResult.IsPreOp ? 1 : 2;
                ActiveSession.WorkingFolder = directoryPath;
                ActiveSession.CaseName = _viewModel.CurrentPatient?.Name ?? "Case";

                PatientManager.Instance.UpdateSessionMetadata(ActiveSession);
                _metadataCapturedInPicker = true;

                await MainThread.InvokeOnMainThreadAsync(() => evergineApplication.ViewerScene.ClearAllModels());

                await MainThread.InvokeOnMainThreadAsync(() => evergineApplication.ViewerScene.SetOperativeSide(pickerResult.IsLeftSide));

                SetLoadingState(true, "Loading assigned STL files...");
                var persistedMeshes = new List<(string Name, string FilePath)>();
                foreach (var kvp in pickerResult.MeshAssignments)
                {
                    await LoadStlWithRoleAsync(kvp.Value, kvp.Key);
                    persistedMeshes.Add((kvp.Key.ToString(), kvp.Value));
                }

                PatientManager.Instance.ReplaceSessionMeshes(ActiveSession, persistedMeshes);
                
                // Hydrate models and roles
                foreach(var mesh in ActiveSession.Meshes)
                {
                    if (Enum.TryParse(mesh.Name, true, out MeshRole role)) mesh.Role = role;
                }

                await HydrateSessionMeshModelsAsync();
                AttachMeshModelBindings();
                RefreshMeshManagementPanel();
                SetLoadingState(false);

                if (ActiveSession.Meshes.Count > 0)
                {
                    StartPipelineStep(new[] { "GenerateIsosurfaces", "LoadSurfaces" }, "Load Surfaces");
                }
            }
            catch (Exception ex)
            {
                SetLoadingState(false);
                Console.WriteLine($"Error loading STL directory: {ex.Message}");
            }
        }

        private async Task LoadStlWithRoleAsync(string path, MeshRole role)
        {
            try { await MainThread.InvokeOnMainThreadAsync(() => evergineApplication.ViewerScene.AddOrUpdateModel(role.ToString(), path)); }
            catch (Exception ex) { Console.WriteLine($"[Evergine] Failed to render '{path}': {ex.Message}"); }
        }

        private Task UndoLoadSurfacesAsync()
        {
            if (ActiveSession == null) return Task.CompletedTask;

            evergineApplication.ViewerScene.ClearAllModels();
            _selectedMeshModel = null;
            _metadataCapturedInPicker = false;
            
            PatientManager.Instance.ClearSessionMeshes(ActiveSession);
            PatientManager.Instance.ResetLoadSurfaceProgress(ActiveSession);
            
            ClearMeshModelBindings();
            RefreshMeshManagementPanel();
            UpdateSelectedMeshDetails();
            return Task.CompletedTask;
        }
        #endregion

        #region Step 1 — Session Metadata
        private void BuildLateralityRows()
        {
            if (ActiveSession == null) return;
            SessionLeftRadio.IsChecked = ActiveSession.Laterality == 1;
            SessionRightRadio.IsChecked = ActiveSession.Laterality != 1;
        }

        private void BuildPrePostOpRows()
        {
            if (ActiveSession == null) return;
            SessionPreOpRadio.IsChecked = ActiveSession.PreOpOrPostOp == 1;
            SessionPostOpRadio.IsChecked = ActiveSession.PreOpOrPostOp == 2;
        }

        private void OnLateralityAndPrePostOpConfirmed(object sender, EventArgs e)
        {
            if (ActiveSession == null) return;

            ActiveSession.Laterality = SessionLeftRadio.IsChecked ? 1 : 2;
            ActiveSession.PreOpOrPostOp = SessionPostOpRadio.IsChecked ? 2 : 1;
            
            PatientManager.Instance.UpdateSessionMetadata(ActiveSession);
            evergineApplication?.ViewerScene?.SetOperativeSide(ActiveSession.IsLeftSide);
            OnStepCompleted(true);
        }
        #endregion

        #region Other Pipeline Step Handlers
        private void OnCartProjClicked(object sender, EventArgs e)
        {
            StartPipelineStep(new[] { "InitialCartilageProjection", "CartilageSmoothing" }, "Cartilage Projection");
        }

        private void OnAlignmentClicked(object sender, EventArgs e)
        {
            StartPipelineStep(new[] { "PelvisAlignment", "FemurAlignment" }, "Alignment");
        }

        private void OnCutPaoClicked(object sender, EventArgs e)
        {
            StartPipelineStep(new[] { "PAO_Cut" }, "Cut PAO Fragment");
        }

        private void OnCalcOverexposeClicked(object sender, EventArgs e)
        {
            StartPipelineStep(new[] { "OverExposure" }, "Calculate Overexposures");
        }

        private void OnRegionalContactClicked(object sender, EventArgs e)
        {
            StartPipelineStep(new[] { "GenerateRegionalSubchondralBone" }, "Regional Contact Stresses");
        }

        private async void OnRunDEAClicked(object sender, EventArgs e)
        {
            double defaultWeight = _viewModel.CurrentPatient?.BodyWeight ?? 0;
            var popup = new VarInputPopup(defaultWeight);
            await this.ShowPopupAsync(popup);

            var inputs = popup.InputResult;
            if (inputs == null) return;

            PatientManager.Instance.UpdatePatientBodyWeight(_viewModel.CurrentPatient, inputs.BodyWeight);
            StartPipelineStep(new[] { "DEARun" }, "Run DEA", inputs);
        }
        #endregion

        #region Pipeline Core Logic
        private void StartPipelineStep(IReadOnlyList<string> actions, string uiStepName, DEAInputModel? inputs = null)
        {
            if (ActiveSession == null) return;
            
            var currentCmd = _pipelineCommands[ActiveSession.CurrentStepIndex];
            if (currentCmd.ActiveTask != null && !currentCmd.ActiveTask.IsCompleted) return;

            currentCmd.ActiveTask = PatientManager.Instance.StartPipelineActionsInBackground(ActiveSession, uiStepName, actions, inputs);
            _ = DisplayAlert("Started", $"{uiStepName} is running.", "OK");
            _ = ObserveRunningStepAsync(currentCmd, uiStepName);
        }

        private async Task ObserveRunningStepAsync(PipelineCommandModel cmd, string uiStepName)
        {
            PipelineStepResult result;
            try { result = await cmd.ActiveTask!; }
            catch (Exception ex) { result = PipelineStepResult.Create(uiStepName, false, -1, ex.Message); }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                cmd.HandleResult(result);
                if (Navigation.NavigationStack.LastOrDefault() == this) await ShowResultPopupAsync(uiStepName, result);
                OnStepCompleted(result.Success);
            });
        }

        public void OnStepCompleted(bool success)
        {
            if (!success || ActiveSession == null) return;

            int current = ActiveSession.CurrentStepIndex;
            if (current >= 0 && current < _pipelineCommands.Count)
            {
                ActiveSession.UndoStack.Push(current);
                PatientManager.Instance.UpdateSessionCurrentStep(ActiveSession, _pipelineCommands[current].StepName);
            }

            if (current == 0 && _metadataCapturedInPicker)
            {
                ActiveSession.UndoStack.Push(1);
                PatientManager.Instance.UpdateSessionCurrentStep(ActiveSession, _pipelineCommands[1].StepName);
                AdvanceToStep(2);
                return;
            }
            AdvanceToStep(current + 1);
        }

        public void AdvanceToStep(int targetStep)
        {
            if (ActiveSession == null) return;

            if (targetStep >= _pipelineCommands.Count)
            {
                foreach (var cmd in _pipelineCommands) if (cmd.StepView != null) SetViewEnabledState(cmd.StepView, false);
                return;
            }

            ActiveSession.CurrentStepIndex = Math.Max(0, targetStep);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (targetStep == 1) { BuildLateralityRows(); BuildPrePostOpRows(); }
                for (int i = 0; i < _pipelineCommands.Count; i++)
                {
                    if (_pipelineCommands[i].StepView != null)
                    {
                        SetViewEnabledState(_pipelineCommands[i].StepView!, i == ActiveSession.CurrentStepIndex);
                    }
                }
                UpdateViewerVisibility(targetStep);
            });
        }

        private async void OnUndoLastStepClicked(object sender, EventArgs e)
        {
            if (ActiveSession == null || ActiveSession.UndoStack.Count == 0) return;
            int undoneIndex = ActiveSession.UndoStack.Pop();
            await _pipelineCommands[undoneIndex].UndoAsync();
            AdvanceToStep(undoneIndex);
        }

        private void RestorePipelinePosition()
        {
            if (ActiveSession == null) return;
            var state = PatientManager.Instance.GetSessionWorkflowState(ActiveSession);
            int stepIndex = ResolveStepIndex(state.CurrentStep, state.IsRunning);
            
            ActiveSession.UndoStack.Clear();
            for (int i = 0; i < stepIndex; i++) ActiveSession.UndoStack.Push(i);
            AdvanceToStep(stepIndex);
        }

        private int ResolveStepIndex(string? stepToken, bool isRunning)
        {
            if (string.IsNullOrEmpty(stepToken) || stepToken == "Not Started") return 0;
            int idx = _pipelineCommands.FindIndex(c => c.StepName.Equals(stepToken, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) return isRunning ? idx : Math.Min(idx + 1, _pipelineCommands.Count - 1);
            return 0;
        }

        private async void OnCancelCurrentProcessClicked(object sender, EventArgs e)
        {
            if (ActiveSession == null) return;

            bool confirm = await DisplayAlert("Reset Session", "Clear everything and reset to Step 0?", "Yes", "No");
            if (!confirm) return;

            await _viewModel.CancelActiveSessionWork();
            ActiveSession.UndoStack.Clear();
            ActiveSession.CurrentStepIndex = 0;

            await MainThread.InvokeOnMainThreadAsync(() => evergineApplication.ViewerScene.ClearAllModels());
            PatientManager.Instance.ClearSessionMeshes(ActiveSession);
            PatientManager.Instance.UpdateSessionCurrentStep(ActiveSession, "Not Started");
            
            _selectedMeshModel = null;
            _metadataCapturedInPicker = false;
            ClearMeshModelBindings();
            RefreshMeshManagementPanel();
            UpdateSelectedMeshDetails();

            AdvanceToStep(0);
        }
        #endregion

        #region Mesh Management
        private void RefreshMeshManagementPanel()
        {
            MeshButtonsStack.Children.Clear();
            if (ActiveSession == null) return;

            foreach (var mesh in ActiveSession.Meshes.OrderBy(m => m.Name))
            {
                var button = new Button
                {
                    Text = mesh.Name,
                    CornerRadius = 8,
                    Padding = new Thickness(10, 8),
                    FontAttributes = FontAttributes.Bold,
                    BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#334155")
                        : Color.FromArgb("#E3EAF4"),
                    TextColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#E2E8F0")
                        : Color.FromArgb("#1E2A38"),
                    HorizontalOptions = LayoutOptions.Fill
                };

                mesh.ActionButton = button;
                button.Clicked += (_, _) => OnMeshRoleButtonClicked(mesh);
                MeshButtonsStack.Children.Add(button);
            }

            ApplyMeshButtonSelectionState();
        }

        private void OnMeshRoleButtonClicked(MeshModel mesh)
        {
            _selectedMeshModel = mesh;
            ApplyMeshButtonSelectionState();
            UpdateSelectedMeshDetails();
            evergineApplication.ViewerScene.HighlightModel(mesh.SceneKey);
        }

        private void ApplyMeshButtonSelectionState()
        {
            if (ActiveSession == null) return;

            foreach (var mesh in ActiveSession.Meshes)
            {
                if (mesh.ActionButton == null) continue;

                bool isSelected = _selectedMeshModel?.Id == mesh.Id;
                bool darkMode = Application.Current?.RequestedTheme == AppTheme.Dark;
                
                mesh.ActionButton.BackgroundColor = isSelected
                    ? Color.FromArgb("#2D6CDF")
                    : (darkMode ? Color.FromArgb("#334155") : Color.FromArgb("#E3EAF4"));
                mesh.ActionButton.TextColor = isSelected
                    ? Colors.White
                    : (darkMode ? Color.FromArgb("#E2E8F0") : Color.FromArgb("#1E2A38"));
            }
        }

        private void UpdateSelectedMeshDetails()
        {
            if (_selectedMeshModel == null)
            {
                SelectedMeshRoleLabel.Text = "None";
                SelectedMeshPathLabel.Text = "No mesh selected.";
                _isUpdatingMeshPropertiesUi = true;
                SelectedMeshVisibleSwitch.IsEnabled = false;
                SelectedMeshVisibleSwitch.IsToggled = false;
                CenterXEntry.IsEnabled = false;
                CenterYEntry.IsEnabled = false;
                CenterZEntry.IsEnabled = false;
                ApplyCenterButton.IsEnabled = false;
                CenterXEntry.Text = string.Empty;
                CenterYEntry.Text = string.Empty;
                CenterZEntry.Text = string.Empty;
                _isUpdatingMeshPropertiesUi = false;
                return;
            }

            SelectedMeshRoleLabel.Text = _selectedMeshModel.Role?.ToString() ?? _selectedMeshModel.Name;
            SelectedMeshPathLabel.Text = _selectedMeshModel.FilePath ?? "Path unavailable.";

            _isUpdatingMeshPropertiesUi = true;
            SelectedMeshVisibleSwitch.IsEnabled = true;
            CenterXEntry.IsEnabled = true;
            CenterYEntry.IsEnabled = true;
            CenterZEntry.IsEnabled = true;
            ApplyCenterButton.IsEnabled = true;

            SelectedMeshVisibleSwitch.IsToggled = _selectedMeshModel.IsVisible;
            CenterXEntry.Text = _selectedMeshModel.Center.X.ToString("F4");
            CenterYEntry.Text = _selectedMeshModel.Center.Y.ToString("F4");
            CenterZEntry.Text = _selectedMeshModel.Center.Z.ToString("F4");
            _isUpdatingMeshPropertiesUi = false;
        }

        private void OnClearMeshHighlightClicked(object sender, EventArgs e)
        {
            _selectedMeshModel = null;
            ApplyMeshButtonSelectionState();
            UpdateSelectedMeshDetails();
            evergineApplication.ViewerScene.HighlightModel(null);
        }

        private async Task LoadSessionMeshesIntoViewerAsync()
        {
            if (evergineApplication?.ViewerScene == null || ActiveSession == null) return;

            SetLoadingState(true, "Loading meshes into 3D viewer...");
            try
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    evergineApplication.ViewerScene.ClearAllModels();
                    evergineApplication.ViewerScene.SetOperativeSide(ActiveSession.IsLeftSide);
                });

                ClearMeshModelBindings();
                await HydrateSessionMeshModelsAsync();

                foreach (var mesh in ActiveSession.Meshes)
                {
                    if (string.IsNullOrEmpty(mesh.FilePath)) continue;

                    try
                    {
                        await MainThread.InvokeOnMainThreadAsync(() =>
                        {
                            evergineApplication.ViewerScene.AddOrUpdateModel(mesh.SceneKey, mesh.FilePath);
                            evergineApplication.ViewerScene.SetModelVisible(mesh.SceneKey, mesh.IsVisible);
                        });
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Viewer] Could not load mesh '{mesh.Name}': {ex.Message}");
                    }
                }

                AttachMeshModelBindings();
            }
            finally
            {
                SetLoadingState(false);
            }
        }

        private async Task HydrateSessionMeshModelsAsync()
        {
            if (ActiveSession == null) return;

            foreach (var mesh in ActiveSession.Meshes)
            {
                try
                {
                    if (!File.Exists(mesh.FilePath)) continue;
                    mesh.StlModel = await Task.Run(() => StlLoader.LoadBinary(mesh.FilePath));
                    if (mesh.Role == null && Enum.TryParse(mesh.Name, true, out MeshRole role)) mesh.Role = role;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[MeshModel] Could not hydrate STL for '{mesh.Name}': {ex.Message}");
                }
            }
        }

        private void AttachMeshModelBindings()
        {
            if (ActiveSession == null) return;

            foreach (var mesh in ActiveSession.Meshes)
            {
                if (_meshModelHandlers.ContainsKey(mesh.Id)) continue;

                PropertyChangedEventHandler handler = (_, args) =>
                {
                    if (args.PropertyName == nameof(MeshModel.IsVisible))
                    {
                        evergineApplication?.ViewerScene?.SetModelVisible(mesh.SceneKey, mesh.IsVisible);
                    }
                    else if (args.PropertyName == nameof(MeshModel.Center))
                    {
                        evergineApplication?.ViewerScene?.SetModelCenter(
                            mesh.SceneKey,
                            new global::Evergine.Mathematics.Vector3(mesh.Center.X, mesh.Center.Y, mesh.Center.Z));
                    }

                    if (_selectedMeshModel?.Id == mesh.Id)
                    {
                        MainThread.BeginInvokeOnMainThread(() => UpdateSelectedMeshDetails());
                    }
                };

                mesh.PropertyChanged += handler;
                _meshModelHandlers[mesh.Id] = handler;
            }
        }

        private void ClearMeshModelBindings()
        {
            if (ActiveSession == null)
            {
                _meshModelHandlers.Clear();
                return;
            }

            foreach (var mesh in ActiveSession.Meshes)
            {
                if (_meshModelHandlers.TryGetValue(mesh.Id, out var handler))
                {
                    mesh.PropertyChanged -= handler;
                }
            }
            _meshModelHandlers.Clear();
        }

        private void OnSelectedMeshVisibilityToggled(object sender, ToggledEventArgs e)
        {
            if (_isUpdatingMeshPropertiesUi || _selectedMeshModel == null) return;
            _selectedMeshModel.IsVisible = e.Value;
            PatientManager.Instance.UpdateMeshProperties(_selectedMeshModel);
        }

        private async void OnApplyMeshCenterClicked(object sender, EventArgs e)
        {
            if (_selectedMeshModel == null) return;

            if (!float.TryParse(CenterXEntry.Text, out float x)
                || !float.TryParse(CenterYEntry.Text, out float y)
                || !float.TryParse(CenterZEntry.Text, out float z))
            {
                await DisplayAlert("Invalid Center", "Please enter numeric X, Y, and Z center values.", "OK");
                return;
            }

            _selectedMeshModel.Center = new System.Numerics.Vector3(x, y, z);
            PatientManager.Instance.UpdateMeshProperties(_selectedMeshModel);
        }
        #endregion

        #region Helpers
        private void SetLoadingState(bool isLoading, string message = "Processing...")
        {
            ButtonsLoadingOverlay.IsVisible = isLoading;
            LoadingMessageLabel.Text = message;
        }

        private async Task ShowResultPopupAsync(string stepName, PipelineStepResult result)
        {
            await DisplayAlert($"Info — {stepName}", result.Message, "OK");
        }

        private static void SetViewEnabledState(View view, bool enabled)
        {
            view.IsEnabled = enabled;
            view.Opacity = enabled ? 1.0 : 0.45;
        }

        private void UpdateViewerVisibility(int step)
        {
            if (evergineApplication?.ViewerScene == null || ActiveSession == null) return;
            var roles = PipelineConfig.StepVisibility[step];
            foreach (var mesh in ActiveSession.Meshes)
            {
                bool visible = roles == null || (mesh.Role.HasValue && roles.Contains(mesh.Role.Value));
                evergineApplication.ViewerScene.SetModelVisible(mesh.SceneKey, visible);
            }
        }
        #endregion
    }
}

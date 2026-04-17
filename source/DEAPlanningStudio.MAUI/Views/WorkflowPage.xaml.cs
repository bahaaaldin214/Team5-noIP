using CommunityToolkit.Maui;       // ShowPopupAsync extension method (PopupExtensions)
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Storage;
using DEAPlanningStudio;
using DEAPlanningStudio.MAUI.Models;
using DEAPlanningStudio.MAUI.Services;
using DEAPlanningStudio.MAUI.ViewModels;
using DEAPlanningStudio.MAUI.Views;
using Main.WinUI;
using System.ComponentModel;

namespace Main
{
    public partial class WorkflowPage : ContentPage
    {
        private readonly MyApplication evergineApplication;

        // ── Mesh Role Registry ────────────────────────────────────────────
        //
        // When the user loads an STL file they are asked to assign it a
        // MeshRole (e.g. OpPelvis, OpFemur). The role is then used as the
        // Evergine scene key so we can find the mesh later by name instead
        // of by a meaningless integer.
        //
        // _roleToKey maps  MeshRole -> Evergine key string (same as role name)
        // _roleLabels is the ordered list shown in the action-sheet picker.
        //
        private readonly Dictionary<MeshRole, string> _roleToKey = new();

        private readonly Dictionary<MeshRole, string> _roleToFilePath = new();

        // ── Patient Session Flags ─────────────────────────────────────────
        // IsLeftSide / IsPostOp are kept as public bools for MATLAB bridge compat.
        // They are now derived from the per-bone dictionaries below.

        public bool IsLeftSide { get; private set; } = false;
        // false = Pre-Op (default), true = Post-Op
        public bool IsPostOp   { get; private set; } = false;

        private RadioButton? _sessionLeftRadio;
        private RadioButton? _sessionPostOpRadio;

        // ── Per-Step Viewer Visibility Map ────────────────────────────────
        //
        // Defines which mesh roles should be VISIBLE in the 3D viewer at
        // each pipeline step. Index matches pipelineSteps array.
        //
        // null  -> show ALL loaded meshes (no filtering)
        // empty -> hide ALL meshes
        // list  -> show only the listed roles (others are hidden)
        //
        private static readonly MeshRole[]?[] _stepVisibility =
        {
            // 0 - Load surfaces:               show everything that's been loaded
            null,
            // 1 - Session Metadata:            show all bone components
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
            // 2 - Cartilage projection:        bone + cartilage on operative side
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
            // 3 - Alignment:                   pelvis and femur alignment
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.RightPelvisSubchon, MeshRole.PelvisSubchon 
            },
            // 4 - Cut PAO fragment:            pelvis + the fragment being cut
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon 
            },
            // 5 - Run DEA:                     full operative side
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon 
            },
            // 6 - Calculate overexposures:     cartilage + fragment
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
            // 7 - Regional contact stresses:   show everything
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
        };

        private readonly List<PipelineCommandModel> _pipelineCommands;
        private readonly Stack<int> _undoStack = new();
        private readonly Dictionary<MeshRole, Button> _meshRoleButtons = new();
        private readonly Dictionary<int, PropertyChangedEventHandler> _meshModelHandlers = new();
        private int currentStep = 0;
        private Task<PipelineStepResult>? _activeStepTask;
        private MeshRole? _selectedMeshRole;
        private MeshModel? _selectedMeshModel;
        private bool _isUpdatingMeshPropertiesUi;
        private bool _metadataCapturedInPicker;
        private bool _sceneReady;

        private readonly MainViewModel _viewModel;

        public WorkflowPage(MainViewModel viewModel)
        {
            InitializeComponent();
            _pipelineCommands = new List<PipelineCommandModel>
            {
                new("Load Surfaces", PickStl, undoAsync: UndoLoadSurfacesAsync),
                new("Session Metadata", Laterality, undoAsync: UndoSessionMetadataAsync),
                new("Cartilage Projection", CartProj, undoAsync: UndoCartilageProjectionAsync),
                new("Alignment", Alignment, undoAsync: UndoAlignmentAsync),
                new("Cut PAO Fragment", CutPao, undoAsync: UndoCutPaoAsync),
                new("Run DEA", RunDea, undoAsync: UndoDeaAsync),
                new("Calculate Overexposures", CalcOverexpose, undoAsync: UndoOverexposureAsync),
                new("Regional Contact Stresses", RegionalContact, undoAsync: UndoRegionalContactAsync),
            };

            // Start at step 0 — only PickStl is enabled (all are visible; others disabled in XAML).
            currentStep                    = 0;
            this.evergineApplication       = new MyApplication();
            this.evergineApplication.SceneReady += OnSceneReady;
            this.evergineView.Application  = this.evergineApplication;
            _viewModel                     = viewModel;
            BindingContext                 = _viewModel;
            _viewModel.CurrentPatient      = PatientManager.Instance.ActivePatient;
            RefreshMeshManagementPanel();
            RestorePipelinePosition();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            SyncWorkflowUiAndViewer();
        }


        private void OnSceneReady(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _sceneReady = true;
                SyncWorkflowUiAndViewer();
            });
        }

        private void SyncWorkflowUiAndViewer()
        {
            if (!_sceneReady)
            {
                return;
            }

            LoadSessionMeshesIntoViewer();
            RefreshMeshManagementPanel();
            UpdateSelectedMeshDetails(_selectedMeshRole);
            RestorePipelinePosition();
        }

        // ════════════════════════════════════════════════════════════════
        //  STEP 0 — LOAD SURFACES
        // ════════════════════════════════════════════════════════════════

        private async void OnPickStlClicked(object sender, EventArgs e)
        {
            try
            {
                // ── Require a patient name before anything is loaded ──────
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
                        await DisplayAlert(
                            "Patient Required",
                            "A patient name is required before loading surfaces. " +
                            "All loaded files are tied to this patient record.",
                            "OK");
                        return;
                    }

                    try
                    {
                        PatientManager.Instance.CreatePatient(patientName, mrn: "");
                        Console.WriteLine($"[Patient] Created patient: {patientName}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[PatientManager] Native call failed (expected on Mac): {ex.Message}");
                    }
                }

                // ── Folder picker ─────────────────────────────────────────
                var folderResult = await FolderPicker.Default.PickAsync(CancellationToken.None);
                if (!folderResult.IsSuccessful) return;

                string directoryPath = folderResult.Folder.Path;

                // ── Scan for .stl files ───────────────────────────────────
                string[] stlFiles = Directory.GetFiles(
                    directoryPath, "*.stl", SearchOption.TopDirectoryOnly);

                if (stlFiles.Length == 0)
                {
                    await DisplayAlert(
                        "No STL Files Found",
                        "The selected folder contains no .stl files.\n" +
                        "Please choose the folder that holds the patient surface files.",
                        "OK");
                    return;
                }

                // ── Bone assignment popup ─────────────────────────────────
                var assignmentPopup = new StlDirectoryPickerPopup(directoryPath, stlFiles);
                var rawResult = await this.ShowPopupAsync(assignmentPopup);
                var pickerResult = rawResult as PickerResult ?? assignmentPopup.Result;

                if (pickerResult == null) return;

                // Update Session Metadata
                _viewModel.ActiveSession.Laterality = pickerResult.IsLeftSide ? 1 : 2;
                _viewModel.ActiveSession.PreOpOrPostOp = pickerResult.IsPreOp ? 1 : 2;
                _viewModel.ActiveSession.WorkingFolder = directoryPath;
                _viewModel.ActiveSession.CaseName = _viewModel.CurrentPatient?.Name ?? "Case";

                PatientManager.Instance.UpdateSessionMetadata(_viewModel.ActiveSession);
                _metadataCapturedInPicker = true;

                evergineApplication.ViewerScene.ClearAllModels();
                _roleToKey.Clear();
                _roleToFilePath.Clear();

                // Apply operative side to viewer
                evergineApplication.ViewerScene.SetOperativeSide(pickerResult.IsLeftSide);

                // ── Load each assigned file ───────────────────────────────
                var persistedMeshes = new List<(string Name, string FilePath)>();
                foreach (var kvp in pickerResult.MeshAssignments)
                {
                    var role = kvp.Key;
                    var filePath = kvp.Value;
                    await LoadStlWithRoleAsync(filePath, role);
                    _roleToFilePath[role] = filePath; // saved for Steps 1 & 2
                    persistedMeshes.Add((role.ToString(), filePath));
                }
                PatientManager.Instance.ReplaceSessionMeshes(_viewModel.ActiveSession, persistedMeshes);
                HydrateSessionMeshModels();
                AttachMeshModelBindings();
                RefreshMeshManagementPanel();

                if (_roleToKey.Count == 0)
                {
                    return;
                }

                StartPipelineStep(
                    new[] { "GenerateIsosurfaces", "LoadSurfaces" },
                    "Load Surfaces");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading STL directory: {ex.Message}");
            }
        }

        private async Task LoadStlWithRoleAsync(string path, MeshRole role)
        {
            string key = role.ToString();
            _roleToKey[role] = key;
            Console.WriteLine($"Registered {role} -> '{key}' from {System.IO.Path.GetFileName(path)}");

            try { evergineApplication.ViewerScene.AddOrUpdateModel(key, path); }
            catch (Exception ex) { Console.WriteLine($"[Evergine] Failed to render '{path}': {ex.Message}"); }

            await Task.CompletedTask;
        }

        // ════════════════════════════════════════════════════════════════
        //  STEP 1 — SESSION METADATA (single selection for all meshes)
        // ════════════════════════════════════════════════════════════════
        //
        private void BuildLateralityRows()
        {
            LateralityRowsContainer.Children.Clear();

            bool defaultLeft = _viewModel.ActiveSession?.Laterality switch
            {
                1 => true,
                2 => false,
                _ => _roleToFilePath.Values.Any(p =>
                    Path.GetFileName(p).Contains("_L", StringComparison.OrdinalIgnoreCase))
            };

            _sessionLeftRadio = new RadioButton
            {
                Content = "Left",
                GroupName = "SessionLaterality",
                IsChecked = defaultLeft
            };
            var rightRadio = new RadioButton
            {
                Content = "Right",
                GroupName = "SessionLaterality",
                IsChecked = !defaultLeft
            };

            LateralityRowsContainer.Add(new HorizontalStackLayout
            {
                Spacing = 20,
                HorizontalOptions = LayoutOptions.Center,
                Children = { _sessionLeftRadio, rightRadio },
            });
        }

        // Combined confirm — reads both laterality and pre/post op selections
        // before advancing to the next pipeline step.
        private void OnLateralityAndPrePostOpConfirmed(object sender, EventArgs e)
        {
            IsLeftSide = _sessionLeftRadio?.IsChecked ?? false;
            Console.WriteLine($"Global IsLeftSide = {IsLeftSide}");

            IsPostOp = _sessionPostOpRadio?.IsChecked ?? false;
            Console.WriteLine($"Global IsPostOp = {IsPostOp}");

            if (_viewModel.ActiveSession != null)
            {
                _viewModel.ActiveSession.Laterality = IsLeftSide ? 1 : 2;
                _viewModel.ActiveSession.PreOpOrPostOp = IsPostOp ? 2 : 1;
                PatientManager.Instance.UpdateSessionMetadata(_viewModel.ActiveSession);
            }

            // Re-apply operative/non-operative materials immediately when side changes.
            evergineApplication?.ViewerScene?.SetOperativeSide(IsLeftSide);

            OnStepCompleted(true);
        }

        private void BuildPrePostOpRows()
        {
            PrePostOpRowsContainer.Children.Clear();

            var preOpRadio = new RadioButton
            {
                Content = "Pre-Op",
                GroupName = "SessionVisitType",
                IsChecked = _viewModel.ActiveSession?.PreOpOrPostOp != 2
            };
            _sessionPostOpRadio = new RadioButton
            {
                Content = "Post-Op",
                GroupName = "SessionVisitType",
                IsChecked = _viewModel.ActiveSession?.PreOpOrPostOp == 2
            };

            PrePostOpRowsContainer.Add(new HorizontalStackLayout
            {
                Spacing = 20,
                HorizontalOptions = LayoutOptions.Center,
                Children = { preOpRadio, _sessionPostOpRadio },
            });
        }


        // ════════════════════════════════════════════════════════════════
        //  STEPS 3–6, 8–9 — DUMMY HANDLERS (stub until MATLAB bridge ready)
        //
        //  Each handler prints a console message so you can confirm the
        //  button was reached, then immediately advances the pipeline.
        //  Replace Console.WriteLine + OnStepCompleted with the real
        //  MATLAB call when the bridge is ready.
        // ════════════════════════════════════════════════════════════════

        // Step 3 — Cartilage Projection
        private void OnCartProjClicked(object sender, EventArgs e)
        {
            StartPipelineStep(
                new[] { "InitialCartilageProjection", "CartilageSmoothing" },
                "Cartilage Projection",
                onSuccess: r => {
                    Console.WriteLine($"[SUCCESS] Cartilage Projection: {r.Message}");
                    },
                onFailure: r => {Console.WriteLine($"[FAILURE] Cartilage Projection: {r.Message}");
                    });
        }

        // Step 4 — Alignment (Pelvis + Femur)
        private void OnAlignmentClicked(object sender, EventArgs e)
        {
            StartPipelineStep(
                new[] { "PelvisAlignment", "FemurAlignment" },
                "Alignment",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Alignment: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Alignment: {r.Message}"));
        }

        // Step 6 — Cut PAO Fragment
        private void OnCutPaoClicked(object sender, EventArgs e)
        {
            StartPipelineStep(
                new[] { "PAO_Cut" },
                "Cut PAO Fragment",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Cut PAO Fragment: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Cut PAO Fragment: {r.Message}"));
        }

        // Step 8 — Calculate Overexposures
        private void OnCalcOverexposeClicked(object sender, EventArgs e)
        {
            StartPipelineStep(
                new[] { "OverExposure" },
                "Calculate Overexposures",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Calculate Overexposures: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Calculate Overexposures: {r.Message}"));
        }

        // Step 9 — Regional Contact Stresses
        private void OnRegionalContactClicked(object sender, EventArgs e)
        {
            StartPipelineStep(
                new[] { "GenerateRegionalSubchondralBone" },
                "Regional Contact Stresses",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Regional Contact Stresses: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Regional Contact Stresses: {r.Message}"));
        }

        // ── Misc handlers  ────────────────────────────────────
        private void OnRemoveStlClicked(object sender, EventArgs e)     { }
        private void OnRunProcessingClicked(object sender, EventArgs e) { Console.WriteLine("Run Processing Clicked");OnStepCompleted(true); }
        private void OnResetViewClicked(object sender, EventArgs e)     { Console.WriteLine("Reset View Clicked"); OnStepCompleted(true);}

        // ── Run DEA ──────────────────────────────────────────
        private async void OnRunDEAClicked(object sender, EventArgs e)
        {
            double defaultWeight = _viewModel.CurrentPatient?.BodyWeight
                ?? PatientManager.Instance.ActivePatient?.BodyWeight
                ?? 0;
            var popup = defaultWeight > 0
                ? new VarInputPopup(defaultWeight)
                : new VarInputPopup();
            await this.ShowPopupAsync(popup);

            var inputs = popup.InputResult;
            if (inputs == null) return;

            Console.WriteLine($"DEA inputs received:");
            Console.WriteLine($"  Body Weight : {inputs.BodyWeight} kg");
            Console.WriteLine($"  AP Spring   : {inputs.APSpring} N/mm");
            Console.WriteLine($"  ML Spring   : {inputs.MLSpring} N/mm");
            Console.WriteLine($"  Tolerance   : {inputs.Tolerance}");
            Console.WriteLine($"  Iterations  : {inputs.Iterations}");
            Console.WriteLine($"  Gait Params : {inputs.GaitParams}");

            PatientManager.Instance.UpdatePatientBodyWeight(_viewModel.CurrentPatient, inputs.BodyWeight);
            StartPipelineStep(
                new[] { "DEARun" },
                "Run DEA",
                inputs,
                onSuccess: r => Console.WriteLine($"[SUCCESS] Run DEA: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Run DEA: {r.Message}"));
        }

        private void StartPipelineStep(
            IReadOnlyList<string> actions,
            string uiStepName,
            DEAInputModel? inputs = null,
            Action<PipelineStepResult>? onSuccess = null,
            Action<PipelineStepResult>? onFailure = null)
        {
            if (_viewModel.ActiveSession == null)
            {
                _ = DisplayAlert("Pipeline", "No active session is available.", "OK");
                return;
            }

            if (_activeStepTask != null && !_activeStepTask.IsCompleted)
            {
                _ = DisplayAlert("Pipeline", "A step is already running for this session.", "OK");
                return;
            }

            if (PatientManager.Instance.IsSessionRunning(_viewModel.ActiveSession))
            {
                _ = DisplayAlert("Pipeline", "This session already has a running background step.", "OK");
                return;
            }

            onSuccess ??= r => Console.WriteLine($"[SUCCESS] {uiStepName}: {r.Message}");
            onFailure ??= r => Console.WriteLine($"[FAILURE] {uiStepName}: {r.Message}");

            _activeStepTask = PatientManager.Instance.StartPipelineActionsInBackground(
                _viewModel.ActiveSession,
                uiStepName,
                actions,
                inputs);

            _ = DisplayAlert("Started", $"{uiStepName} is running in the background.", "OK");
            _ = ObserveRunningStepAsync(_activeStepTask, uiStepName, onSuccess, onFailure);
        }

        private async Task ObserveRunningStepAsync(
            Task<PipelineStepResult> stepTask,
            string uiStepName,
            Action<PipelineStepResult> onSuccess,
            Action<PipelineStepResult> onFailure)
        {
            PipelineStepResult result;
            try
            {
                result = await stepTask;
            }
            catch (Exception ex)
            {
                result = PipelineStepResult.Create(uiStepName, false, -1, ex.Message);
            }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (result.Success)
                {
                    onSuccess(result);
                }
                else
                {
                    onFailure(result);
                }

                if (Navigation.NavigationStack.LastOrDefault() == this)
                {
                    await ShowResultPopupAsync(uiStepName, result);
                }

                OnStepCompleted(result.Success);
            });
        }

        private async void OnBackToPatientsClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        private async void OnCancelCurrentProcessClicked(object sender, EventArgs e)
        {
            if (_viewModel.ActiveSession == null)
            {
                await DisplayAlert("Cancel", "No active session is running.", "OK");
                return;
            }

            bool confirm = await DisplayAlert("Reset Session", "This will clear all loaded meshes and reset the pipeline to Step 0. Are you sure?", "Yes", "No");
            if (!confirm) return;

            await _viewModel.CancelActiveSessionWork();
            SetLoadingState(false);
            _activeStepTask = null;
            _undoStack.Clear();
            currentStep = 0;

            // Clear models and data
            evergineApplication.ViewerScene.ClearAllModels();
            PatientManager.Instance.ClearSessionMeshes(_viewModel.ActiveSession);
            PatientManager.Instance.UpdateSessionCurrentStep(_viewModel.ActiveSession, "Not Started");
            
            _roleToKey.Clear();
            _roleToFilePath.Clear();
            _selectedMeshRole = null;
            _selectedMeshModel = null;
            _metadataCapturedInPicker = false;
            ClearMeshModelBindings();
            RefreshMeshManagementPanel();
            UpdateSelectedMeshDetails(null);

            AdvanceToStep(0);
            await DisplayAlert("Cancel", "Session has been reset.", "OK");
        }

        private async void OnUndoLastStepClicked(object sender, EventArgs e)
        {
            if (_activeStepTask != null && !_activeStepTask.IsCompleted)
            {
                await DisplayAlert("Undo", "A step is still running. Cancel or wait for completion first.", "OK");
                return;
            }

            if (_undoStack.Count == 0)
            {
                await DisplayAlert("Undo", "No completed steps to undo.", "OK");
                return;
            }

            int undoneStepIndex = _undoStack.Pop();
            var command = _pipelineCommands[undoneStepIndex];

            await command.UndoAsync();
            AdvanceToStep(undoneStepIndex);
            if (undoneStepIndex == 0)
            {
                PatientManager.Instance.UpdateSessionCurrentStep(_viewModel.ActiveSession, "Not Started");
            }
            else
            {
                PatientManager.Instance.UpdateSessionCurrentStep(_viewModel.ActiveSession, command.StepName);
            }
            await DisplayAlert("Undo", $"Returned to '{command.StepName}'. You can run it again.", "OK");
        }

        private Task UndoLoadSurfacesAsync()
        {
            evergineApplication.ViewerScene.ClearAllModels();

            _roleToKey.Clear();
            _roleToFilePath.Clear();
            _selectedMeshRole = null;
            _selectedMeshModel = null;
            _metadataCapturedInPicker = false;
            PatientManager.Instance.ClearSessionMeshes(_viewModel.ActiveSession);
            PatientManager.Instance.ResetLoadSurfaceProgress(_viewModel.ActiveSession);
            ClearMeshModelBindings();
            RefreshMeshManagementPanel();
            UpdateSelectedMeshDetails(null);
            return Task.CompletedTask;
        }
        private static Task UndoSessionMetadataAsync() => Task.CompletedTask;
        private static Task UndoCartilageProjectionAsync() => Task.CompletedTask;
        private static Task UndoAlignmentAsync() => Task.CompletedTask;
        private static Task UndoCutPaoAsync() => Task.CompletedTask;
        private static Task UndoDeaAsync() => Task.CompletedTask;
        private static Task UndoOverexposureAsync() => Task.CompletedTask;
        private static Task UndoRegionalContactAsync() => Task.CompletedTask;

        private void SetLoadingState(bool isLoading, string message = "Processing...")
        {
            ButtonsLoadingOverlay.IsVisible = isLoading;
            LoadingMessageLabel.Text = message;
        }

        private async Task ShowResultPopupAsync(string stepName, PipelineStepResult result)
        {
            string status = result.Success ? "Success" : "Failure";
            string message = result.Success
                ? result.Message
                : $"{result.Message} (code: {result.NativeCode})";

            await DisplayAlert($"Info — {stepName} {status}", message, "OK");
        }

        // ════════════════════════════════════════════════════════════════
        //  PIPELINE STEP-THROUGH LOGIC
        // ════════════════════════════════════════════════════════════════

        public void OnStepCompleted(bool success)
        {
            if (!success)
            {
                Console.WriteLine($"Step {currentStep} failed. Staying on current step.");
                return;
            }

            if (currentStep >= 0 && currentStep < _pipelineCommands.Count)
            {
                var completedCommand = _pipelineCommands[currentStep];
                _undoStack.Push(currentStep);
                PatientManager.Instance.UpdateSessionCurrentStep(_viewModel.ActiveSession, completedCommand.StepName);
            }

            Console.WriteLine($"Step {currentStep} completed successfully.");
            if (currentStep == 0 && _metadataCapturedInPicker)
            {
                // Metadata is already captured in the STL picker; keep pipeline state in sync.
                _undoStack.Push(1);
                PatientManager.Instance.UpdateSessionCurrentStep(_viewModel.ActiveSession, _pipelineCommands[1].StepName);
                AdvanceToStep(2);
                return;
            }

            AdvanceToStep(currentStep + 1);
        }

        /// <summary>
        /// Jump to a specific pipeline step.
        /// Builds the dynamic rows for Steps 1 and 2 before showing them,
        /// and updates the 3D viewer to show only the meshes relevant to
        /// that step (defined in <see cref="_stepVisibility"/>).
        /// </summary>
        public void AdvanceToStep(int targetStep)
        {
            if (targetStep >= _pipelineCommands.Count)
            {
                for (int i = 0; i < _pipelineCommands.Count; i++)
                {
                    if (_pipelineCommands[i].StepView != null)
                    {
                        SetViewEnabledState(_pipelineCommands[i].StepView!, false);
                    }
                }
                Console.WriteLine("All pipeline steps completed!");
                return;
            }

            if (targetStep < 0) targetStep = 0;
            currentStep = targetStep;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                // ── UI: enable only the current step's button/panel ──────
                // Build dynamic rows just before the step becomes active,
                // so they always reflect the current set of loaded bones.
                if (targetStep == 1) { BuildLateralityRows(); BuildPrePostOpRows(); }

                for (int i = 0; i < _pipelineCommands.Count; i++)
                {
                    if (_pipelineCommands[i].StepView != null)
                    {
                        SetViewEnabledState(_pipelineCommands[i].StepView!, false);
                    }
                }

                var activeView = _pipelineCommands[targetStep].StepView;
                if (activeView != null)
                {
                    SetViewEnabledState(activeView, true);
                }

                // ── 3D Viewer: show only meshes relevant to this step ─────
                // UpdateViewerVisibility is called here (inside the same
                // dispatch as the UI update) so both changes happen together.
                try { UpdateViewerVisibility(targetStep); }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Viewer] Visibility update failed at step {targetStep}: {ex.Message}");
                }
            });

            Console.WriteLine($"[Pipeline] Now on step {currentStep}: {_pipelineCommands[currentStep].StepName}");
        }

        private static void SetViewEnabledState(View view, bool enabled)
        {
            view.IsEnabled = enabled;
            view.Opacity = enabled ? 1.0 : 0.45;

            if (view is Layout layout)
            {
                foreach (var child in layout.Children)
                {
                    if (child is View childView)
                    {
                        SetViewEnabledState(childView, enabled);
                    }
                }
            }
        }

        private sealed class PipelineCommandModel
        {
            public PipelineCommandModel(string stepName, View? stepView = null, Func<Task>? undoAsync = null)
            {
                StepName = stepName;
                StepView = stepView;
                UndoAsync = undoAsync ?? (() => Task.CompletedTask);
            }

            public string StepName { get; }
            public View? StepView { get; }
            public Func<Task> UndoAsync { get; }
        }

        private void UpdateViewerVisibility(int step)
        {
            if (evergineApplication?.ViewerScene == null)
            {
                Console.WriteLine("[Viewer] Scene not ready — skipping visibility update.");
                return;
            }

            if (step < 0 || step >= _stepVisibility.Length)
            {
                Console.WriteLine($"[Viewer] Step {step} out of range — showing all models based on their IsVisible state.");
                foreach (var mesh in _viewModel.ActiveSession.Meshes)
                {
                    evergineApplication.ViewerScene.SetModelVisible(mesh.Name, mesh.IsVisible);
                }
                return;
            }

            MeshRole[]? rolesForStep = _stepVisibility[step];

            if (rolesForStep == null)
            {
                // null entry means "show everything loaded" - but still respect their IsVisible property
                Console.WriteLine($"[Viewer] Step {step} — showing ALL loaded models (respecting IsVisible).");
                foreach (var mesh in _viewModel.ActiveSession.Meshes)
                {
                    evergineApplication.ViewerScene.SetModelVisible(mesh.Name, mesh.IsVisible);
                }
                return;
            }

            // Resolve role names to the Evergine keys that were registered
            // when each STL was loaded (key == role.ToString()).
            // Roles not yet loaded are silently skipped.
            var sessionMeshes = _viewModel.ActiveSession.Meshes.ToDictionary(m => m.Name);

            foreach (var kvp in _roleToKey)
            {
                var role = kvp.Key;
                var key = kvp.Value;
                
                bool shouldBeVisibleAtThisStep = rolesForStep.Contains(role);
                bool userWantsVisible = !sessionMeshes.TryGetValue(key, out var mesh) || mesh.IsVisible;

                evergineApplication.ViewerScene.SetModelVisible(key, shouldBeVisibleAtThisStep && userWantsVisible);
            }
        }

        public void ResetPipeline() => AdvanceToStep(0);

        private void RestorePipelinePosition()
        {
            var session = _viewModel.ActiveSession;
            var state = PatientManager.Instance.GetSessionWorkflowState(session);
            string? runningStep = PatientManager.Instance.GetRunningStepName(session);
            bool isRunning = PatientManager.Instance.IsSessionRunning(session) || state.IsRunning;
            string stepToken = runningStep ?? state.CurrentStep;
            int stepIndex = ResolveStepIndex(stepToken, isRunning);

            _undoStack.Clear();
            for (int i = 0; i < stepIndex; i++)
            {
                _undoStack.Push(i);
            }

            currentStep = stepIndex;
            AdvanceToStep(stepIndex);
        }

        private int ResolveStepIndex(string? stepToken, bool isRunning)
        {
            if (string.IsNullOrWhiteSpace(stepToken))
            {
                return 0;
            }

            if (stepToken.Equals("Not Started", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            int namedIndex = _pipelineCommands.FindIndex(c => c.StepName.Equals(stepToken, StringComparison.OrdinalIgnoreCase));
            if (namedIndex >= 0)
            {
                return isRunning ? namedIndex : Math.Min(namedIndex + 1, _pipelineCommands.Count - 1);
            }

            if (!_actionStepMap.TryGetValue(stepToken, out var actionState))
            {
                return 0;
            }

            if (isRunning || !actionState.IsTerminalAction)
            {
                return actionState.StepIndex;
            }

            return Math.Min(actionState.StepIndex + 1, _pipelineCommands.Count - 1);
        }

        private void RefreshMeshManagementPanel()
        {
            MeshButtonsStack.Children.Clear();
            _meshRoleButtons.Clear();

            foreach (var role in _roleToKey.Keys.OrderBy(r => r.ToString(), StringComparer.OrdinalIgnoreCase))
            {
                var button = new Button
                {
                    Text = role.ToString(),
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

                button.Clicked += (_, _) => OnMeshRoleButtonClicked(role);
                MeshButtonsStack.Children.Add(button);
                _meshRoleButtons[role] = button;
            }

            ApplyMeshButtonSelectionState(_selectedMeshRole);
        }

        private void OnMeshRoleButtonClicked(MeshRole role)
        {
            if (!_roleToKey.TryGetValue(role, out string? key))
            {
                return;
            }

            _selectedMeshRole = role;
            ApplyMeshButtonSelectionState(role);
            UpdateSelectedMeshDetails(role);
            evergineApplication.ViewerScene.HighlightModel(key);
        }

        private void ApplyMeshButtonSelectionState(MeshRole? selectedRole)
        {
            foreach (var pair in _meshRoleButtons)
            {
                bool isSelected = selectedRole.HasValue && selectedRole.Value == pair.Key;
                bool darkMode = Application.Current?.RequestedTheme == AppTheme.Dark;
                pair.Value.BackgroundColor = isSelected
                    ? Color.FromArgb("#2D6CDF")
                    : (darkMode ? Color.FromArgb("#334155") : Color.FromArgb("#E3EAF4"));
                pair.Value.TextColor = isSelected
                    ? Colors.White
                    : (darkMode ? Color.FromArgb("#E2E8F0") : Color.FromArgb("#1E2A38"));
            }
        }

        private void UpdateSelectedMeshDetails(MeshRole? role)
        {
            if (!role.HasValue)
            {
                SelectedMeshRoleLabel.Text = "None";
                SelectedMeshPathLabel.Text = "No mesh selected.";
                _selectedMeshModel = null;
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

            SelectedMeshRoleLabel.Text = role.Value.ToString();
            if (_roleToFilePath.TryGetValue(role.Value, out string? path))
            {
                SelectedMeshPathLabel.Text = path;
            }
            else
            {
                SelectedMeshPathLabel.Text = "Path unavailable.";
            }

            _selectedMeshModel = GetMeshModelByRole(role.Value);
            _isUpdatingMeshPropertiesUi = true;
            bool enabled = _selectedMeshModel != null;
            SelectedMeshVisibleSwitch.IsEnabled = enabled;
            CenterXEntry.IsEnabled = enabled;
            CenterYEntry.IsEnabled = enabled;
            CenterZEntry.IsEnabled = enabled;
            ApplyCenterButton.IsEnabled = enabled;

            if (enabled)
            {
                SelectedMeshVisibleSwitch.IsToggled = _selectedMeshModel!.IsVisible;
                CenterXEntry.Text = _selectedMeshModel.Center.X.ToString("F4");
                CenterYEntry.Text = _selectedMeshModel.Center.Y.ToString("F4");
                CenterZEntry.Text = _selectedMeshModel.Center.Z.ToString("F4");
            }
            _isUpdatingMeshPropertiesUi = false;
        }

        private void OnClearMeshHighlightClicked(object sender, EventArgs e)
        {
            _selectedMeshRole = null;
            ApplyMeshButtonSelectionState(null);
            UpdateSelectedMeshDetails(null);
            evergineApplication.ViewerScene.HighlightModel(null);
        }

        private void LoadSessionMeshesIntoViewer()
        {
            evergineApplication?.ViewerScene?.ClearAllModels();
            _roleToKey.Clear();
            _roleToFilePath.Clear();
            _selectedMeshRole = null;
            _selectedMeshModel = null;
            ClearMeshModelBindings();

            var session = _viewModel.ActiveSession;
            if (session == null)
            {
                return;
            }

            // Restore operative side visual state
            bool isLeft = session.Laterality == 1;
            evergineApplication?.ViewerScene?.SetOperativeSide(isLeft);

            HydrateSessionMeshModels();
            foreach (var mesh in session.Meshes)
            {
                if (!Enum.TryParse(mesh.Name, true, out MeshRole role))
                {
                    continue;
                }

                string resolvedPath = ResolveMeshFilePath(session, mesh);
                if (!File.Exists(resolvedPath))
                {
                    Console.WriteLine($"[Viewer] Missing mesh file for '{mesh.Name}': {mesh.FilePath}");
                    continue;
                }

                _roleToKey[role] = mesh.Name;
                _roleToFilePath[role] = resolvedPath;

                try
                {
                    evergineApplication?.ViewerScene?.AddOrUpdateModel(mesh.Name, resolvedPath);
                    evergineApplication?.ViewerScene?.SetModelVisible(mesh.Name, mesh.IsVisible);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Viewer] Could not load mesh '{mesh.Name}' from '{resolvedPath}': {ex.Message}");
                }
            }

            AttachMeshModelBindings();
        }

        private string ResolveMeshFilePath(SessionModel session, MeshModel mesh)
        {
            if (File.Exists(mesh.FilePath))
            {
                return mesh.FilePath;
            }

            if (!string.IsNullOrWhiteSpace(session.WorkingFolder))
            {
                string candidate = Path.Combine(session.WorkingFolder, Path.GetFileName(mesh.FilePath));
                if (File.Exists(candidate))
                {
                    mesh.FilePath = candidate;
                    if (mesh.Id > 0)
                    {
                        PatientManager.Instance.UpdateMeshPath(mesh);
                    }
                    return candidate;
                }
            }

            return mesh.FilePath;
        }

        private void HydrateSessionMeshModels()
        {
            var session = _viewModel.ActiveSession;
            if (session == null)
            {
                return;
            }

            foreach (var mesh in session.Meshes)
            {
                try
                {
                    if (!File.Exists(mesh.FilePath))
                    {
                        continue;
                    }

                    var stl = StlLoader.LoadBinary(mesh.FilePath);
                    mesh.StlModel = stl;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[MeshModel] Could not hydrate STL for '{mesh.Name}': {ex.Message}");
                }
            }
        }

        private void AttachMeshModelBindings()
        {
            var session = _viewModel.ActiveSession;
            if (session == null)
            {
                return;
            }

            foreach (var mesh in session.Meshes)
            {
                if (_meshModelHandlers.ContainsKey(mesh.Id))
                {
                    continue;
                }

                PropertyChangedEventHandler handler = (_, args) =>
                {
                    if (args.PropertyName == nameof(MeshModel.IsVisible))
                    {
                        ApplyMeshVisibilityToViewer(mesh);
                    }
                    else if (args.PropertyName == nameof(MeshModel.Center))
                    {
                        ApplyMeshCenterToViewer(mesh);
                    }

                    if (_selectedMeshModel?.Id == mesh.Id)
                    {
                        MainThread.BeginInvokeOnMainThread(() => UpdateSelectedMeshDetails(_selectedMeshRole));
                    }
                };

                mesh.PropertyChanged += handler;
                _meshModelHandlers[mesh.Id] = handler;
            }
        }

        private void ClearMeshModelBindings()
        {
            var session = _viewModel.ActiveSession;
            if (session == null)
            {
                _meshModelHandlers.Clear();
                return;
            }

            foreach (var mesh in session.Meshes)
            {
                if (_meshModelHandlers.TryGetValue(mesh.Id, out var handler))
                {
                    mesh.PropertyChanged -= handler;
                }
            }
            _meshModelHandlers.Clear();
        }

        private MeshModel? GetMeshModelByRole(MeshRole role)
        {
            return _viewModel.ActiveSession?.Meshes.FirstOrDefault(m =>
                m.Name.Equals(role.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        private void OnSelectedMeshVisibilityToggled(object sender, ToggledEventArgs e)
        {
            if (_isUpdatingMeshPropertiesUi || _selectedMeshModel == null)
            {
                return;
            }

            _selectedMeshModel.IsVisible = e.Value;
            ApplyMeshVisibilityToViewer(_selectedMeshModel);
            PatientManager.Instance.UpdateMeshProperties(_selectedMeshModel);
        }

        private async void OnApplyMeshCenterClicked(object sender, EventArgs e)
        {
            if (_selectedMeshModel == null)
            {
                return;
            }

            if (!float.TryParse(CenterXEntry.Text, out float x)
                || !float.TryParse(CenterYEntry.Text, out float y)
                || !float.TryParse(CenterZEntry.Text, out float z))
            {
                await DisplayAlert("Invalid Center", "Please enter numeric X, Y, and Z center values.", "OK");
                return;
            }

            _selectedMeshModel.Center = new System.Numerics.Vector3(x, y, z);
            ApplyMeshCenterToViewer(_selectedMeshModel);
            PatientManager.Instance.UpdateMeshProperties(_selectedMeshModel);
        }

        private void ApplyMeshVisibilityToViewer(MeshModel mesh)
        {
            evergineApplication?.ViewerScene?.SetModelVisible(mesh.Name, mesh.IsVisible);
        }

        private void ApplyMeshCenterToViewer(MeshModel mesh)
        {
            evergineApplication?.ViewerScene?.SetModelCenter(
                mesh.Name,
                new global::Evergine.Mathematics.Vector3(mesh.Center.X, mesh.Center.Y, mesh.Center.Z));
        }

        private static readonly Dictionary<string, ActionStepState> _actionStepMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GenerateIsosurfaces"] = new ActionStepState(0, false),
            ["LoadSurfaces"] = new ActionStepState(0, true),
            ["InitialCartilageProjection"] = new ActionStepState(2, false),
            ["CartilageSmoothing"] = new ActionStepState(2, true),
            ["PelvisAlignment"] = new ActionStepState(3, false),
            ["FemurAlignment"] = new ActionStepState(3, true),
            ["PAO_Cut"] = new ActionStepState(4, true),
            ["DEARun"] = new ActionStepState(5, true),
            ["OverExposure"] = new ActionStepState(6, true),
            ["GenerateRegionalSubchondralBone"] = new ActionStepState(7, true),
        };

        private sealed record ActionStepState(int StepIndex, bool IsTerminalAction);
    }
}


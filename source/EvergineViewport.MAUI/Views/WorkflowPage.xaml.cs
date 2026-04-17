using CommunityToolkit.Maui;       // ShowPopupAsync extension method (PopupExtensions)
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Storage;
using EvergineViewport;
using EvergineViewport.MAUI.Models;
using EvergineViewport.MAUI.Services;
using EvergineViewport.MAUI.ViewModels;
using EvergineViewport.MAUI.Views;
using Main.WinUI;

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

        // Per-bone results (true = Left / true = Post-Op)
        private Dictionary<MeshRole, bool> _roleLaterality = new();
        private Dictionary<MeshRole, bool> _rolePrePostOp  = new();

        // Dynamic radio rows — filled by Build*Rows() and read at Confirm time
        private readonly List<(MeshRole Role, RadioButton LeftRadio)>   _lateralityRadioRows = new();
        private readonly List<(MeshRole Role, RadioButton PostOpRadio)> _prePostOpRadioRows  = new();

        // ── Role label helpers ────────────────────────────────────────────
        private static readonly (MeshRole Role, string Label)[] _roleLabels =
        {
            (MeshRole.PelvisSubchon,    "Pelvic Subchondral Bone"),
            (MeshRole.FemurSubchon,     "Femoral Subchondral Bone"),
            (MeshRole.RegionalSubchon,  "Regional Subchondral Bone"),
            (MeshRole.Other,            "Other / Unknown"),
        };

        private static readonly Dictionary<MeshRole, string> _roleLabelMap =
            _roleLabels
                .Where(r => r.Role != MeshRole.Other && r.Role != MeshRole.Unknown)
                .ToDictionary(r => r.Role, r => r.Label);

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

            // WE CAN ADD OTHER MESHROLES IN LATER, THIS IS JUST SO WE CAN RUN STUFF RN
        {
            // 0 - Load surfaces:               show everything that's been loaded
            null,
            // 1 - Laterality + Pre/Post Op:    full picture for both decisions
            new[] { MeshRole.PelvisSubchon, MeshRole.FemurSubchon,
                    MeshRole.RegionalSubchon },
            // 2 - Cartilage projection:        bone + cartilage on operative side
            new[] { MeshRole.PelvisSubchon, MeshRole.FemurSubchon,
                    MeshRole.RegionalSubchon },
            // 3 - Alignment:                   pelvis and femur alignment
            new[] { MeshRole.PelvisSubchon },
            // 4 - Cut PAO fragment:            pelvis + the fragment being cut
            new[] { MeshRole.PelvisSubchon, MeshRole.FemurSubchon },
            // 5 - Run DEA:                     full operative side
            new[] { MeshRole.PelvisSubchon, MeshRole.FemurSubchon },
            // 6 - Calculate overexposures:     cartilage + fragment
            new[] { MeshRole.PelvisSubchon, MeshRole.FemurSubchon,
                    MeshRole.RegionalSubchon },
            // 7 - Regional contact stresses:   show everything
            new[] { MeshRole.PelvisSubchon, MeshRole.FemurSubchon,
                    MeshRole.RegionalSubchon },
        };

        // ── Pipeline State ───────────────────────────────────────────────
        //
        // The pipeline is a sequence of steps the user walks through in
        // order. Each step corresponds to one button in the sidebar.
        // All buttons are always visible; only the CURRENT step's button
        // is enabled at any time.
        //
        // pipelineSteps[i] is the View (button or picker) for step i.
        // currentStep tracks which step the user is currently on (0-indexed).
        //
        // Step index | Button          | What it does
        // ----------|-----------------|------------------------------------
        //     0     | PickStl         | Load patient surfaces
        //     1     | Laterality      | Choose L/R hip AND Pre/Post-Op
        //     2     | CartProj        | Run cartilage projection
        //     3     | Alignment       | Run pelvis + femur alignment
        //     4     | CutPao          | Cut PAO fragment
        //     5     | RunDea          | Run DEA (shows popup for weight)
        //     6     | CalcOverexpose  | Calculate overexposures
        //     7     | RegionalContact | Regional contact stresses
        //
        private View[] pipelineSteps;
        private int currentStep = 0;

        private readonly MainViewModel _viewModel;

        public WorkflowPage(MainViewModel viewModel)
        {
            InitializeComponent();

            // The ordered list of pipeline steps.
            // INDEX MATTERS — this is the order the user walks through.
            // If need to add/remove/reorder steps, change this array
            // and update the step index table in the comment above.
            pipelineSteps = new View[]
            {
                PickStl,           // 0 - Load surfaces
                Laterality,        // 1 - Choose laterality + pre/post op (combined)
                CartProj,          // 2 - Cartilage projection
                Alignment,         // 3 - Pelvis + Femur alignment
                CutPao,            // 5 - Cut PAO fragment
                RunDea,            // 6 - Run DEA
                CalcOverexpose,    // 7 - Calculate overexposures
                RegionalContact    // 8 - Regional contact stresses
            };

            // Start at step 0 — only PickStl is enabled (all are visible; others disabled in XAML).
            currentStep                    = 0;
            this.evergineApplication       = new MyApplication();
            this.evergineView.Application  = this.evergineApplication;
            _viewModel                     = viewModel;
            BindingContext                 = _viewModel;
            _viewModel.CurrentPatient      = PatientManager.Instance.ActivePatient;
        }


        private void OnSceneReady(object? sender, EventArgs e)
        {
            // Scene is created, we can reopen "unsaved/autosave" changes here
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
                await this.ShowPopupAsync(assignmentPopup);

                var assignments = assignmentPopup.AssignmentResult;
                if (assignments == null || assignments.Count == 0) return;

                // ── Load each assigned file ───────────────────────────────
                foreach (var (role, filePath) in assignments)
                {
                    await LoadStlWithRoleAsync(filePath, role);
                    _roleToFilePath[role] = filePath; // saved for Steps 1 & 2
                }

                if (_roleToKey.Count == 0)
                {
                    return;
                }

                await ExecutePipelineStepAsync(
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

            try { PatientManager.Instance.ImportMesh(name: key, filePath: path); }
            catch (Exception ex) { Console.WriteLine($"[PatientManager] ImportMesh failed (expected on Mac): {ex.Message}"); }

            await Task.CompletedTask;
        }

        // ════════════════════════════════════════════════════════════════
        //  STEP 1 — LATERALITY  (per-bone, inline)
        // ════════════════════════════════════════════════════════════════
        //
        //  Auto-detect: filename starts with "L_" → Left pre-checked.
        //  Everything else → Right pre-checked.
        //  User reviews and clicks "Confirm Side".

        private void BuildLateralityRows()
        {
            LateralityRowsContainer.Children.Clear();
            _lateralityRadioRows.Clear();

            foreach (var (role, filePath) in _roleToFilePath)
            {
                string fileName    = System.IO.Path.GetFileName(filePath);
                string label       = _roleLabelMap.TryGetValue(role, out string? lbl) ? lbl : role.ToString();
                bool   defaultLeft = fileName.Contains("_L", StringComparison.OrdinalIgnoreCase);
                string groupName   = $"Lat_{role}";

                LateralityRowsContainer.Add(new Label
                {
                    Text = label, FontSize = 13, FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#333333"),
                });
                LateralityRowsContainer.Add(new Label
                {
                    Text = $"File: {fileName}", FontSize = 11,
                    TextColor = Color.FromArgb("#999999"),
                });

                var rightRadio = new RadioButton { Content = "Right", GroupName = groupName, IsChecked = !defaultLeft };
                var leftRadio  = new RadioButton { Content = "Left",  GroupName = groupName, IsChecked =  defaultLeft };

                LateralityRowsContainer.Add(new HorizontalStackLayout
                {
                    Spacing = 20, HorizontalOptions = LayoutOptions.Start,
                    Children = { leftRadio, rightRadio },
                });
                LateralityRowsContainer.Add(new BoxView
                {
                    HeightRequest = 1, BackgroundColor = Color.FromArgb("#EEEEEE"),
                    Margin = new Thickness(0, 4, 0, 2),
                });

                _lateralityRadioRows.Add((role, leftRadio));
            }
        }

        // Combined confirm — reads both laterality and pre/post op selections
        // before advancing to the next pipeline step.
        private void OnLateralityAndPrePostOpConfirmed(object sender, EventArgs e)
        {
            // ── Laterality ────────────────────────────────────────────────
            _roleLaterality = new Dictionary<MeshRole, bool>();
            foreach (var (role, leftRadio) in _lateralityRadioRows)
            {
                _roleLaterality[role] = leftRadio.IsChecked;
                Console.WriteLine($"Laterality: {role} → {(leftRadio.IsChecked ? "Left" : "Right")}");
            }
            if (_roleLaterality.TryGetValue(MeshRole.PelvisSubchon, out bool opLeft))
                IsLeftSide = opLeft;
            else if (_roleLaterality.Values.Any())
                IsLeftSide = _roleLaterality.Values.First();
            Console.WriteLine($"Global IsLeftSide = {IsLeftSide}");
            // TODO: PatientManager.Instance.SetLaterality(_roleLaterality);

            // ── Pre / Post Op ─────────────────────────────────────────────
            _rolePrePostOp = new Dictionary<MeshRole, bool>();
            foreach (var (role, postOpRadio) in _prePostOpRadioRows)
            {
                _rolePrePostOp[role] = postOpRadio.IsChecked;
                Console.WriteLine($"PrePostOp: {role} → {(postOpRadio.IsChecked ? "Post-Op" : "Pre-Op")}");
            }
            if (_rolePrePostOp.TryGetValue(MeshRole.PelvisSubchon, out bool opPostOp))
                IsPostOp = opPostOp;
            else if (_rolePrePostOp.Values.Any())
                IsPostOp = _rolePrePostOp.Values.First();
            Console.WriteLine($"Global IsPostOp = {IsPostOp}");
            // TODO: PatientManager.Instance.SetPrePostOp(_rolePrePostOp);

            OnStepCompleted(true);
        }

        // ════════════════════════════════════════════════════════════════
        //  STEP 2 — PRE / POST OP  (per-bone, inline — mirrors Laterality)
        // ════════════════════════════════════════════════════════════════
        //
        //  Default: Pre-Op for every bone (no auto-detect from filename).
        //  User only needs to change the bones that are Post-Op.
        //  Clicking "Confirm Visit" works exactly like "Confirm Side".

        private void BuildPrePostOpRows()
        {
            PrePostOpRowsContainer.Children.Clear();
            _prePostOpRadioRows.Clear();

            foreach (var (role, filePath) in _roleToFilePath)
            {
                string fileName  = System.IO.Path.GetFileName(filePath);
                string label     = _roleLabelMap.TryGetValue(role, out string? lbl) ? lbl : role.ToString();
                string groupName = $"PPO_{role}";

                // ── Bone label ────────────────────────────────────────────
                PrePostOpRowsContainer.Add(new Label
                {
                    Text = label, FontSize = 13, FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#333333"),
                });

                // ── File name hint ────────────────────────────────────────
                PrePostOpRowsContainer.Add(new Label
                {
                    Text = $"File: {fileName}", FontSize = 11,
                    TextColor = Color.FromArgb("#999999"),
                });

                // ── Radio pair: Pre-Op (default) / Post-Op ────────────────
                // Pre-Op is always pre-checked — the user only flips bones
                // that are actually from a post-operative scan.
                var preOpRadio  = new RadioButton { Content = "Pre-Op",  GroupName = groupName, IsChecked = true  };
                var postOpRadio = new RadioButton { Content = "Post-Op", GroupName = groupName, IsChecked = false };

                PrePostOpRowsContainer.Add(new HorizontalStackLayout
                {
                    Spacing = 20, HorizontalOptions = LayoutOptions.Start,
                    Children = { preOpRadio, postOpRadio },
                });

                // ── Divider ───────────────────────────────────────────────
                PrePostOpRowsContainer.Add(new BoxView
                {
                    HeightRequest = 1, BackgroundColor = Color.FromArgb("#EEEEEE"),
                    Margin = new Thickness(0, 4, 0, 2),
                });

                // Store PostOp radio — IsChecked == true means Post-Op.
                _prePostOpRadioRows.Add((role, postOpRadio));
            }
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
        private async void OnCartProjClicked(object sender, EventArgs e)
        {
            //all await methods block the main thread, you can launch the loading screen before the next call and close it in the callbacks
            await ExecutePipelineStepAsync(
                new[] { "InitialCartilageProjection", "CartilageSmoothing" },
                "Cartilage Projection",
                onSuccess: r => {
                    Console.WriteLine($"[SUCCESS] Cartilage Projection: {r.Message}");
                    //show success, hide loading
                    },
                onFailure: r => {Console.WriteLine($"[FAILURE] Cartilage Projection: {r.Message}");
                    //show failure, hide loading
                    });
        }

        // Step 4 — Alignment (Pelvis + Femur)
        private async void OnAlignmentClicked(object sender, EventArgs e)
        {
            await ExecutePipelineStepAsync(
                new[] { "PelvisAlignment", "FemurAlignment" },
                "Alignment",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Alignment: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Alignment: {r.Message}"));
        }

        // Step 6 — Cut PAO Fragment
        private async void OnCutPaoClicked(object sender, EventArgs e)
        {
            await ExecutePipelineStepAsync(
                new[] { "PAO_Cut" },
                "Cut PAO Fragment",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Cut PAO Fragment: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Cut PAO Fragment: {r.Message}"));
        }

        // Step 8 — Calculate Overexposures
        private async void OnCalcOverexposeClicked(object sender, EventArgs e)
        {
            await ExecutePipelineStepAsync(
                new[] { "OverExposure" },
                "Calculate Overexposures",
                onSuccess: r => Console.WriteLine($"[SUCCESS] Calculate Overexposures: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Calculate Overexposures: {r.Message}"));
        }

        // Step 9 — Regional Contact Stresses
        private async void OnRegionalContactClicked(object sender, EventArgs e)
        {
            await ExecutePipelineStepAsync(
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
            var popup = new VarInputPopup();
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

            // TODO: replace the Console.WriteLines above with the real call:
            // await PatientManager.Instance.RunDEA(inputs);
            SetLoadingState(true, "Running DEA...");
            var result = await _viewModel.RunMatlabPipelineWithCallbacks(
                inputs,
                onSuccess: r => Console.WriteLine($"[SUCCESS] Run DEA: {r.Message}"),
                onFailure: r => Console.WriteLine($"[FAILURE] Run DEA: {r.Message}"));
            SetLoadingState(false);

            await ShowResultPopupAsync("Run DEA", result);
            OnStepCompleted(result.Success);

        }

        private async Task ExecutePipelineStepAsync(
            IReadOnlyList<string> actions,
            string uiStepName,
            Action<PipelineStepResult>? onSuccess = null,
            Action<PipelineStepResult>? onFailure = null)
        {
            onSuccess ??= r => Console.WriteLine($"[SUCCESS] {uiStepName}: {r.Message}");
            onFailure ??= r => Console.WriteLine($"[FAILURE] {uiStepName}: {r.Message}");

            SetLoadingState(true, $"Running {uiStepName}...");
            var result = await _viewModel.RunActionGroupWithCallbacks(
                uiStepName,
                actions,
                onSuccess: onSuccess,
                onFailure: onFailure);
            SetLoadingState(false);

            await ShowResultPopupAsync(uiStepName, result);
            OnStepCompleted(result.Success);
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

            await _viewModel.CancelActiveSessionWork();
            SetLoadingState(false);
            await DisplayAlert("Cancel", "Cancellation requested. Native cleanup was triggered.", "OK");
        }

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
            Console.WriteLine($"Step {currentStep} completed successfully.");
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
            if (targetStep >= pipelineSteps.Length)
            {
                for (int i = 0; i < pipelineSteps.Length; i++)
                    pipelineSteps[i].IsEnabled = false;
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

                for (int i = 0; i < pipelineSteps.Length; i++)
                    pipelineSteps[i].IsEnabled = false;
                pipelineSteps[targetStep].IsEnabled = true;

                // ── 3D Viewer: show only meshes relevant to this step ─────
                // UpdateViewerVisibility is called here (inside the same
                // dispatch as the UI update) so both changes happen together.
                try { UpdateViewerVisibility(targetStep); }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Viewer] Visibility update failed at step {targetStep}: {ex.Message}");
                }
            });

            Console.WriteLine($"[Pipeline] Now on step {currentStep}: {pipelineSteps[currentStep].GetType().Name}");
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
                Console.WriteLine($"[Viewer] Step {step} out of range — showing all models.");
                evergineApplication.ViewerScene.ShowOnlyModels(null);
                return;
            }

            MeshRole[]? rolesForStep = _stepVisibility[step];

            if (rolesForStep == null)
            {
                // null entry means "show everything loaded"
                Console.WriteLine($"[Viewer] Step {step} — showing ALL loaded models.");
                evergineApplication.ViewerScene.ShowOnlyModels(null);
                return;
            }

            // Resolve role names to the Evergine keys that were registered
            // when each STL was loaded (key == role.ToString()).
            // Roles not yet loaded are silently skipped.
            var keysToShow = rolesForStep
                .Where(role => _roleToKey.ContainsKey(role))
                .Select(role => _roleToKey[role])
                .ToList();

            Console.WriteLine($"[Viewer] Step {step} — showing: [{string.Join(", ", keysToShow)}]");

            evergineApplication.ViewerScene.ShowOnlyModels(keysToShow);
        }

        public void ResetPipeline() => AdvanceToStep(0);
    }
}

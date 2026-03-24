using CommunityToolkit.Maui;       // ShowPopupAsync extension method (PopupExtensions)
using CommunityToolkit.Maui.Views; // Popup base class
using CommunityToolkit.Maui.Extensions;
using EvergineViewport;
using EvergineViewport.MAUI.Models;
using EvergineViewport.MAUI.Services;
using EvergineViewport.MAUI.ViewModels;
using EvergineViewport.MAUI.Views;
using Main.WinUI;
using SharpGen.Runtime;
using SharpYaml.Tokens;

namespace Main
{
    public partial class MainPage : ContentPage
    {
        private readonly MyApplication evergineApplication;

        // ── Mesh Role Registry ────────────────────────────────────────────
        //
        // When the user loads an STL file they are asked to assign it a
        // MeshRole (e.g. OpPelvis, OpFemur). The role is then used as the
        // Evergine scene key so we can find the mesh later by name instead
        // of by a meaningless integer.
        //
        // _roleToKey maps  MeshRole → Evergine key string (same as role name)
        // _roleLabels is the ordered list shown in the action-sheet picker.
        //
        private readonly Dictionary<MeshRole, string> _roleToKey = new();

        // ── Patient Session Flags ─────────────────────────────────────────
        //
        // Stored when the user picks from the Laterality and PrePostOp
        // pickers. Eventually passed to PatientManager / C++ backend so
        // the MATLAB pipeline knows which side and which visit to process.
        //
        // false = Right (default),  true = Left
        public bool IsLeftSide { get; private set; } = false;
        // false = Pre-Op (default), true = Post-Op
        public bool IsPostOp   { get; private set; } = false;

        private static readonly (MeshRole Role, string Label)[] _roleLabels =
        {
            (MeshRole.OpPelvis,     "Operative Pelvis"),
            (MeshRole.OpFemur,      "Operative Femur"),
            (MeshRole.ContraPelvis, "Contra-lateral Pelvis"),
            (MeshRole.ContraFemur,  "Contra-lateral Femur"),
            (MeshRole.OpPelvisCart, "Operative Pelvis Cartilage"),
            (MeshRole.OpFemurCart,  "Operative Femur Cartilage"),
            (MeshRole.PaoFragment,  "PAO Fragment"),
            (MeshRole.Other,        "Other / Unknown"),
        };

        // ── Per-Step Viewer Visibility Map ────────────────────────────────
        //
        // Defines which mesh roles should be VISIBLE in the 3D viewer at
        // each pipeline step. Index matches pipelineSteps array.
        //
        // null  → show ALL loaded meshes (no filtering)
        // empty → hide ALL meshes
        // list  → show only the listed roles (others are hidden)
        //
        private static readonly MeshRole[]?[] _stepVisibility =
        {
            // 0 - Load surfaces:         show everything that's been loaded
            null,
            // 1 - Laterality:            both sides so the user can pick L/R
            new[] { MeshRole.OpPelvis, MeshRole.OpFemur,
                    MeshRole.ContraPelvis, MeshRole.ContraFemur },
            // 2 - Pre/Post Op:           same — full picture to aid decision
            new[] { MeshRole.OpPelvis, MeshRole.OpFemur,
                    MeshRole.ContraPelvis, MeshRole.ContraFemur },
            // 3 - Cartilage projection:  bone + cartilage on operative side
            new[] { MeshRole.OpPelvis, MeshRole.OpFemur,
                    MeshRole.OpPelvisCart, MeshRole.OpFemurCart },
            // 4 - Pelvis alignment:      just the pelvis being aligned
            new[] { MeshRole.OpPelvis },
            // 5 - Femur alignment:       pelvis as reference + femur
            new[] { MeshRole.OpPelvis, MeshRole.OpFemur },
            // 6 - Cut PAO fragment:      pelvis + the fragment being cut
            new[] { MeshRole.OpPelvis, MeshRole.PaoFragment },
            // 7 - Run DEA:               full operative side
            new[] { MeshRole.OpPelvis, MeshRole.OpFemur,
                    MeshRole.OpPelvisCart, MeshRole.OpFemurCart,
                    MeshRole.PaoFragment },
            // 8 - Calculate overexposures: cartilage + fragment
            new[] { MeshRole.OpPelvisCart, MeshRole.OpFemurCart,
                    MeshRole.PaoFragment },
            // 9 - Regional contact stresses: show everything
            null,
        };

        // ── Pipeline State ───────────────────────────────────────────────
        //
        // The pipeline is a sequence of steps the user walks through in
        // order. Each step corresponds to one button in the sidebar.
        // Only the CURRENT step's button is visible at any time.
        //
        // pipelineSteps[i] is the View (button or picker) for step i.
        // currentStep tracks which step the user is currently on (0-indexed).
        //
        // Step index | Button          | What it does
        // ----------|-----------------|------------------------------------
        //     0     | PickStl         | Load patient surfaces
        //     1     | Laterality      | Choose Left/Right hip
        //     2     | PrePostOp       | Choose Pre-Op or Post-Op
        //     3     | CartProj        | Run cartilage projection
        //     4     | PelvisAlign     | Align pelvis coordinate system
        //     5     | FemurAlign      | Align femur coordinate system
        //     6     | CutPao          | Cut PAO fragment
        //     7     | RunDea          | Run DEA (shows popup for weight)
        //     8     | CalcOverexpose  | Calculate overexposures
        //     9     | RegionalContact | Regional contact stresses
        //
        private View[] pipelineSteps;
        private int currentStep = 0;

        private readonly MainViewModel _viewModel;

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();

            // The ordered list of pipeline steps.
            // INDEX MATTERS — this is the order the user walks through.
            // If need to add/remove/reorder steps, change this array
            // and update the step index table in the comment above.
            pipelineSteps = new View[]
            {
                PickStl,           // 0 - Load surfaces
                Laterality,        // 1 - Choose laterality
                PrePostOp,         // 2 - Choose pre/post op
                CartProj,          // 3 - Cartilage projection
                PelvisAlign,       // 4 - Pelvis alignment
                FemurAlign,        // 5 - Femur alignment
                CutPao,            // 6 - Cut PAO fragment
                RunDea,            // 7 - Run DEA
                CalcOverexpose,    // 8 - Calculate overexposures
                RegionalContact    // 9 - Regional contact stresses
            };

            // Start at step 0 — only PickStl is visible (set in XAML).
            currentStep = 0;

            this.evergineApplication = new MyApplication();
            this.evergineView.Application = this.evergineApplication;

            _viewModel = viewModel;

            BindingContext = _viewModel;
        }


        private void OnSceneReady(object? sender, EventArgs e)
        {
            // Scene is created, we can reopen "unsaved/autosave" changes here
        }

        // ── STL Loading ───────────────────────────────────────────────────
        //
        // Flow when the user clicks "Load Surfaces":
        //
        //  1. If no patient exists yet, ask for a patient name so all
        //     files loaded in this session are grouped together.
        //  2. Show the file picker (multiple files allowed).
        //  3. For each selected file, ask the user which anatomical part
        //     it represents (MeshRole). This is what lets the pipeline
        //     know which mesh to show at each step.
        //  4. Register the mesh with PatientManager (data/processing layer)
        //     AND with HipViewerScene (rendering layer) under the same key.
        //  5. Refresh the viewer so only the meshes for the current step
        //     are shown.
        //

        private async void OnPickStlClicked(object sender, EventArgs e)
        {
            try
            {
                // ── Step 1: ensure there is an active patient ─────────────
                //
                // If PatientManager doesn't have an active patient yet we ask
                // for a name so every STL loaded this session belongs to one
                // patient record (patient grouping).
                //
                if (PatientManager.Instance.ActivePatient == null)
                {
                    string patientName = await DisplayPromptAsync(
                        title:       "New Patient",
                        message:     "Enter a name or ID for this patient:",
                        accept:      "OK",
                        cancel:      "Skip",
                        placeholder: "e.g. Patient_001");

                    // If the user typed something, create the patient record.
                    // If they hit Skip, we still continue — meshes just won't
                    // be associated with a named patient this session.
                    if (!string.IsNullOrWhiteSpace(patientName))
                    {
                        // CreatePatient also calls Native_CreatePatient on the
                        // C++ side. On Mac that DLL isn't present so it will
                        // throw — we catch and log so loading can still proceed.
                        try
                        {
                            PatientManager.Instance.CreatePatient(patientName, mrn: "");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[PatientManager] Native call failed (expected on Mac): {ex.Message}");
                        }
                    }
                }

                // ── Step 2: open the file picker ──────────────────────────
                var stlFileType = new FilePickerFileType(
                    new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.WinUI, new[] { ".stl" } },
                        { DevicePlatform.macOS, new[] { "stl"  } },
                    });

                var options = new PickOptions
                {
                    PickerTitle = "Select one or more STL surface files",
                    FileTypes   = stlFileType,
                };

                var results = await FilePicker.Default.PickMultipleAsync(options);
                if (results == null) return;

                // ── Step 3 & 4: assign a role to each file, then load it ──
                foreach (var result in results)
                {
                    // Build the label list for the action sheet.
                    // Each entry shows the label; we'll look up the role by index.
                    string[] labels = _roleLabels.Select(r => r.Label).ToArray();

                    string chosen = await DisplayActionSheet(
                        title:       $"What is '{result.FileName}'?",
                        cancel:      "Skip this file",
                        destruction: null,
                        buttons:     labels);

                    if (chosen == "Skip this file" || chosen == null)
                    {
                        Console.WriteLine($"Skipped: {result.FileName}");
                        continue;
                    }

                    // Find the MeshRole that matches the chosen label.
                    var match = _roleLabels.FirstOrDefault(r => r.Label == chosen);
                    MeshRole role = match.Role; // defaults to MeshRole.Unknown (0) if not found

                    await LoadStlWithRoleAsync(result.FullPath, role);
                }

                // ── Step 5: advance the pipeline ─────────────────────────
                // At least one file was loaded — step 0 is complete.
                // This hides the Load Surfaces button and shows Laterality.
                if (_roleToKey.Count > 0)
                    OnStepCompleted(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading STL: {ex.Message}");
            }
        }

        /// <summary>
        /// Registers a single STL file with both the rendering layer
        /// (HipViewerScene) and the data layer (PatientManager), using
        /// the role name as a consistent shared key.
        ///
        /// If a mesh with the same role was loaded before it is replaced,
        /// so re-loading an updated file works naturally.
        /// </summary>
        private async Task LoadStlWithRoleAsync(string path, MeshRole role)
        {
            // Use the role name as the key (e.g. "OpPelvis").
            string key = role.ToString();

            // ── Role registry ─────────────────────────────────────────────
            // Register the role FIRST, before anything that could throw.
            // This is what OnPickStlClicked checks to decide whether to
            // advance the pipeline — it must be set regardless of whether
            // Evergine succeeds.
            _roleToKey[role] = key;
            Console.WriteLine($"Registered {role} → key '{key}' from {System.IO.Path.GetFileName(path)}");

            // ── Rendering layer ───────────────────────────────────────────
            // Evergine rendering is best-effort — if it fails the pipeline
            // still advances. The 3D viewer just won't show that mesh.
            try
            {
                evergineApplication.ViewerScene.AddOrUpdateModel(key, path);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Evergine] Failed to render '{path}': {ex.Message}");
            }

            // ── Data layer (PatientManager) ───────────────────────────────
            // Register the mesh so C++ and MATLAB know about it.
            // This call requires the C++ DLL (Windows only), so wrap in try/catch.
            try
            {
                PatientManager.Instance.ImportMesh(name: key, filePath: path);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PatientManager] ImportMesh failed (expected on Mac): {ex.Message}");
            }

            await Task.CompletedTask; // kept async in case we add awaitable work later
        }

        // ── Laterality Toggle ────────────────────────────────────────────
        // Updates IsLeftSide whenever the switch moves.
        // Does NOT advance the pipeline — that happens on Confirm.
        private void OnLateralityToggled(object sender, ToggledEventArgs e)
        {
            IsLeftSide = e.Value; // false = Right, true = Left
        }

        // Confirm button — user is happy with the current switch value.
        private void OnLateralityConfirmed(object sender, EventArgs e)
        {
            Console.WriteLine($"Laterality confirmed: {(IsLeftSide ? "Left" : "Right")}");
            // TODO: PatientManager.Instance.SetLaterality(IsLeftSide);
            OnStepCompleted(true);
        }

        // ── Pre/Post Op Toggle ───────────────────────────────────────────
        // Updates IsPostOp whenever the switch moves.
        private void OnPrePostOpToggled(object sender, ToggledEventArgs e)
        {
            IsPostOp = e.Value; // false = Pre-Op, true = Post-Op
        }

        // Confirm button — user is happy with the current switch value.
        private void OnPrePostOpConfirmed(object sender, EventArgs e)
        {
            Console.WriteLine($"Visit type confirmed: {(IsPostOp ? "Post-Op" : "Pre-Op")}");
            // TODO: PatientManager.Instance.SetPrePostOp(IsPostOp);
            OnStepCompleted(true);
        }

        private void OnRemoveStlClicked(object sender, EventArgs e)
        {
            // evergineApplication.ViewerScene.RemoveModel(key);
        }

        private void OnRunProcessingClicked(object sender, EventArgs e)
        {
            Console.WriteLine("Run Processing Button Clicked");
        }

        private void OnResetViewClicked(object sender, EventArgs e)
        {
            Console.WriteLine("Reset View Clicked");
        }

        // ── Run DEA Button ───────────────────────────────────────────────
        // Shows the VarInputPopup, waits for the user to fill in body weight
        // (and optionally advanced settings), then starts the DEA run.
        private async void OnRunDEAClicked(object sender, EventArgs e)
        {
            // 1. Create the popup. This doesn't show it yet — just builds it.
            var popup = new VarInputPopup();

            // 2. Show the popup and wait.
            //    Execution pauses here until the user clicks Submit or Cancel.
            //    In CommunityToolkit.Maui v12, ShowPopupAsync no longer returns
            //    the result directly — we read it from popup.InputResult instead.
            await this.ShowPopupAsync(popup);

            // 3. If the user clicked Cancel, InputResult is null — do nothing.
            var inputs = popup.InputResult;
            if (inputs == null)
                return;

            // 4. Print inputs to confirm the popup is working correctly.
            Console.WriteLine($"DEA inputs received:");
            Console.WriteLine($"  Body Weight : {inputs.BodyWeight} kg");
            Console.WriteLine($"  AP Spring   : {inputs.APSpring} N/mm");
            Console.WriteLine($"  ML Spring   : {inputs.MLSpring} N/mm");
            Console.WriteLine($"  Tolerance   : {inputs.Tolerance}");
            Console.WriteLine($"  Iterations  : {inputs.Iterations}");
            Console.WriteLine($"  Gait Params : {inputs.GaitParams}");

            // TODO: replace the Console.WriteLines above with the real call:
            // await PatientManager.Instance.RunDEA(inputs);
        }

        // ══════════════════════════════════════════════════════════════
        //  PIPELINE STEP-THROUGH LOGIC
        // ══════════════════════════════════════════════════════════════
        //
        //  How it works:
        //
        //  The sidebar only shows ONE button at a time — the current step.
        //  When a step completes successfully, call OnStepCompleted(true).
        //  This hides the current button and shows the next one.
        //
        //  If a step fails, call OnStepCompleted(false). Nothing changes —
        //  the same button stays visible so the user can retry.
        //
        //  The MATLAB bridge (once wired by another teammate) should call
        //  OnStepCompleted() when each processing function finishes.
        //
        //  Example flow:
        //    App starts → step 0 (PickStl) is visible
        //    User loads surfaces → OnStepCompleted(true)
        //    Step 1 (Laterality picker) appears
        //    User picks Left → OnStepCompleted(true)
        //    Step 2 (PrePostOp picker) appears
        //    ... and so on until all steps are done.
        //

        /// <summary>
        /// Call this when the current pipeline step finishes.
        /// Pass true if the step succeeded, false if it failed.
        /// On success, advances to the next step.
        /// On failure, stays on the current step so the user can retry.
        /// </summary>
        public void OnStepCompleted(bool success) // ------> Bahaa, this is the main function you'll call from the MATLAB bridge after each step finishes. Just pass true/false based on success, and it will handle showing/hiding the correct buttons for the next step.
        {
            if (!success)
            {
                // Step failed — don't advance. The current button stays
                // visible so the user can try again.
                Console.WriteLine($"Step {currentStep} failed. Staying on current step.");
                return;
            }

            Console.WriteLine($"Step {currentStep} completed successfully.");

            // Walk through the pipeline: hide current, show next
            AdvanceToStep(currentStep + 1);
        }

        /// <summary>
        /// Jump to a specific step index.
        ///
        /// Does two things every time it is called:
        ///   1. Updates the sidebar — hides ALL buttons, then shows only
        ///      the one for the target step.
        ///   2. Updates the 3D viewer — shows only the meshes that are
        ///      relevant to the target step (defined in _stepVisibility).
        ///
        /// This is safer than just hiding/showing adjacent steps because
        /// it handles edge cases like skipping steps or resetting to the
        /// beginning with a clean slate.
        /// </summary>
        public void AdvanceToStep(int targetStep)
        {
            // ── Bounds checks ─────────────────────────────────────────────
            if (targetStep >= pipelineSteps.Length)
            {
                for (int i = 0; i < pipelineSteps.Length; i++)
                    pipelineSteps[i].IsVisible = false;

                Console.WriteLine("All pipeline steps completed!");
                // TODO: Show a "Pipeline Complete" banner or export prompt
                return;
            }

            if (targetStep < 0) targetStep = 0;

            currentStep = targetStep;

            // ── 1. Sidebar buttons ────────────────────────────────────────
            // Wrapped in BeginInvokeOnMainThread so this is safe to call
            // from any thread — including Bahaa's MATLAB bridge callbacks.
            MainThread.BeginInvokeOnMainThread(() =>
            {
                for (int i = 0; i < pipelineSteps.Length; i++)
                    pipelineSteps[i].IsVisible = false;

                pipelineSteps[targetStep].IsVisible = true;
            });

            Console.WriteLine($"Now on step {currentStep}: {pipelineSteps[currentStep].GetType().Name}");

            // ── 2. 3D viewer visibility ───────────────────────────────────
            // Isolated in its own try-catch so a rendering error can never
            // prevent the sidebar button from appearing.
            try
            {
                UpdateViewerVisibility(currentStep);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Viewer] Visibility update failed at step {currentStep}: {ex.Message}");
            }
        }

        /// <summary>
        /// Tells the Evergine viewer which meshes to show for the given step.
        ///
        /// Looks up the visibility rule in _stepVisibility[step]:
        ///   • null -> show all loaded meshes (no filtering)
        ///   • list -> show only the roles in the list; hide everything else
        ///
        /// Any role that the user hasn't loaded yet is simply ignored —
        /// ShowOnlyModels() silently skips keys that don't exist in the scene.
        /// </summary>
        private void UpdateViewerVisibility(int step)
        {
            // Guard — scene might not be ready on the very first call
            if (evergineApplication?.ViewerScene == null) return;

            // Guard — step index might be out of range (e.g. after completion)
            if (step < 0 || step >= _stepVisibility.Length)
            {
                evergineApplication.ViewerScene.ShowOnlyModels(null); // show all
                return;
            }

            MeshRole[]? rolesForStep = _stepVisibility[step];

            if (rolesForStep == null)
            {
                // null means "show everything" — no filtering needed
                evergineApplication.ViewerScene.ShowOnlyModels(null);
                return;
            }

            // Convert the role array into the Evergine key strings that
            // were registered when each file was loaded.
            // We only include roles the user has actually loaded so far.
            IEnumerable<string> keysToShow = rolesForStep
                .Where(role => _roleToKey.ContainsKey(role))
                .Select(role => _roleToKey[role]);

            evergineApplication.ViewerScene.ShowOnlyModels(keysToShow);
        }

        /// <summary>
        /// Reset the pipeline back to step 0 (Load Surfaces).
        /// Useful for starting a new patient or retrying from scratch.
        /// </summary>
        public void ResetPipeline()
        {
            AdvanceToStep(0);
        }
    }
}

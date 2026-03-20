using CommunityToolkit.Maui.Views;
using EvergineViewport;
using EvergineViewport.MAUI.Models;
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

        private int keyCounter = 1;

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

        // Open STL file
        private async void OnPickStlClicked(object sender, EventArgs e)
        {
            try
            {
                // Define file type
                var stlFileType = new FilePickerFileType(
                        new Dictionary<DevicePlatform, IEnumerable<string>>
                        {
                    { DevicePlatform.WinUI, new[] { ".stl" } },
                    { DevicePlatform.macOS, new[] { "stl" } }
                        });

                var options = new PickOptions
                {
                    PickerTitle = "Please select an STL file",
                    FileTypes = stlFileType,
                };

                // Open file picker interface
                var results = await FilePicker.Default.PickMultipleAsync(options);

                if (results != null)
                {
                    foreach (var result in results)
                    {
                        string fullPath = result.FullPath;
                        LoadStlModel(fullPath);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error picking file: {ex.Message} {e.ToString()}");
            }
        }

        // Actual passing to Evergine logic
        private void LoadStlModel(string path)
        {
            try
            {
                evergineApplication.ViewerScene.AddOrUpdateModel((keyCounter++).ToString(), path);
            }
            catch (Exception err)
            {
                Console.WriteLine("No good " + err.Message);
            }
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
            var result = await this.ShowPopupAsync(popup);

            // 3. If the user clicked Cancel, result is null — do nothing.
            if (result is not DEAInputModel inputs)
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
        /// Jump to a specific step index. Hides ALL buttons first,
        /// then shows only the target step. This is safer than just
        /// hiding i-1 because it handles edge cases (like skipping
        /// steps or resetting to the beginning).
        /// </summary>
        public void AdvanceToStep(int targetStep)
        {
            // Safety check — don't go past the end
            if (targetStep >= pipelineSteps.Length)
            {
                // All steps are done — hide everything
                for (int i = 0; i < pipelineSteps.Length; i++)
                {
                    pipelineSteps[i].IsVisible = false;
                }

                Console.WriteLine("All pipeline steps completed!");
                // TODO: Show a "Pipeline Complete" message or summary view
                return;
            }

            // Safety check — don't go below 0
            if (targetStep < 0) targetStep = 0;

            // Hide ALL buttons first (clean slate)
            for (int i = 0; i < pipelineSteps.Length; i++)
            {
                pipelineSteps[i].IsVisible = false;
            }

            // Show only the target step's button
            pipelineSteps[targetStep].IsVisible = true;

            // Update the tracker
            currentStep = targetStep;

            Console.WriteLine($"Now on step {currentStep}: {pipelineSteps[currentStep].GetType().Name}");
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

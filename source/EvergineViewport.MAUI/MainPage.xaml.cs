using CommunityToolkit.Maui.Views;
using CommunityToolkit.Maui.Extensions;
using EvergineViewport;
using EvergineViewport.MAUI.ViewModels;
using Main.WinUI;
using SharpGen.Runtime;
using SharpYaml.Tokens;

namespace Main
{
    public partial class MainPage : ContentPage
    {
        private readonly MyApplication evergineApplication;

        private int keyCounter = 1;

        private View[] buttonNames;

        private readonly MainViewModel _viewModel;

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();
            // these are used for cycling through the for loop - will help us know what button to show/hide
            // these are the names of each button/picker (dropdown) in the XAML file
            buttonNames = new View[]
            {
                PickStl, Laterality, PrePostOp, PelvisAlign, FemurAlign, CutPao, CalcOverexpose,
                RegionalContact, RunDea
            };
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
                        // Grab path
                        string fullPath = result.FullPath;

                        // Update the UI so the user sees what they picked
                        // SelectedPathLabel.Text = result.FileName;
                        // SelectedPathLabel.TextColor = Colors.White;
                       

                        // Actually load the model
                        LoadStlModel(fullPath);
                    }
                }
            }
            catch (Exception ex)
            {
                // Error handling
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
            // var key = PathToRemoveEntry.Text;
            // if (string.IsNullOrWhiteSpace(key))
            //     return;

            // evergineApplication.ViewerScene.RemoveModel(key);
        }

        private void OnRunProcessingClicked(object sender, EventArgs e)
        {
            // Stand-in right now for future code, here for prototype
            Console.WriteLine("Run Processing Button Clicked");
        }

        private void OnResetViewClicked(object sender, EventArgs e)
        {
            // Stand-in right now for future code, here for prototype
            Console.WriteLine("Reset View Clicked");
        }

        // ── Run DEA Button ───────────────────────────────────────────────
        // Shows the VarInputPopup, waits for the user to fill in body weight
        // (and optionally advanced settings), then starts the DEA run.
        //
        // "async void" is the correct signature for a MAUI button handler —
        // it lets us use "await" to pause here while the popup is open,
        // without freezing the UI.
        private async void OnRunDEAClicked(object sender, EventArgs e)
        {
            // 1. Create the popup. This doesn't show it yet — just builds it.
            var popup = new VarInputPopup();

            // 2. Show the popup and wait.
            //    Execution pauses here until the user clicks Submit or Cancel.
            await this.ShowPopupAsync(popup);

            var inputs = popup.InputResult;

            // 3. If the user clicked Cancel, result is null — do nothing.
            if (inputs == null)
                return;

            // 4. We have the user's inputs. For now, print them so you can
            //    verify the popup is working before the C++ side is wired up.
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


        // Jump to a specific step index.

        // Does two things every time it's called:
        // 1.) Updates the sidebar - hides all buttons, then shows only the one for the
        // target step.
        // 2.) Updates the 3D viewer - shows only the meshes that are relevant to the
        // target step (defined in _stepVisibility).

        public void AdvanceToStep(int targetStep)
        {
            // i should be 0 for the first step. If we're on step one, there's nothing to hide
            if (i > 0 && i<= buttonNames.Length)
            {
                buttonNames[i - 1].IsVisible = false;
            }


        // Tells the Evergine viewer which meshes to show for the given step.
        // Looks up the visibility rule in _stepVisibility(step):
        // null: show all loaded meshes (no filtering)
        // list: show only the roles in the list; hide everything else

        // Any role that the user hasn't loaded yet is simply ignored
        // ShowOnlyModels() silently skips keys that don't exist in the scene.

        private void UpdateViewerVisibility(int step)
        {
            // Guard — scene might not be ready on the very first call
            if (evergineApplication?.ViewerScene == null) return;

            // Guard — step index might be out of range (e.g. after completion)
            if (step < 0 || step >= _stepVisibility.Length)
            {
                buttonNames[i].IsVisible = true;
            }
        }



      
        // Reset pipeline back to step 0 (Load Surfaces).
        // Useful for starting a new patient or retrying from scratch.
        public void ResetPipeline()
        {
            AdvanceToStep(0);
        }
    }
}
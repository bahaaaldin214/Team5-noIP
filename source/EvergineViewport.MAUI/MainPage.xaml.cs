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

        // Array of every button/picker in the sidebar, in the order they
        // should appear. ShowHideButtons(i) uses this to reveal step i
        // and hide step i-1, walking the user through the pipeline.
        private View[] buttonNames;

        private readonly MainViewModel _viewModel;

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();

            // These are the names of each button/picker (dropdown) in the
            // XAML file — used for cycling through the pipeline steps.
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

        // ── Show/Hide Buttons (Alex's step-through pipeline logic) ───────
        // The buttons are hidden by default (IsVisible="False" in XAML).
        // Call ShowHideButtons(i) after each step completes to advance
        // the sidebar to the next step.
        //
        //   i = 0 → show PickStl (first step, nothing to hide)
        //   i = 1 → hide PickStl, show Laterality
        //   i = 2 → hide Laterality, show PrePostOp
        //   ... and so on through the pipeline
        //
        private void ShowHideButtons(int i)
        {
            // Hide the previous step's button (if there is one)
            if (i > 0 && i <= buttonNames.Length)
            {
                buttonNames[i - 1].IsVisible = false;
            }

            // Show the current step's button
            if (i >= 0 && i < buttonNames.Length)
            {
                buttonNames[i].IsVisible = true;
            }
        }
    }
}

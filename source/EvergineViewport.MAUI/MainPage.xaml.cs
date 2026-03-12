using CommunityToolkit.Maui.Views;
using EvergineViewport;
using EvergineViewport.MAUI.Models;
using EvergineViewport.MAUI.ViewModels;
using EvergineViewport.MAUI.Views;
using Main.WinUI;
using SharpYaml.Tokens;

namespace Main
{
    public partial class MainPage : ContentPage
    {
        private readonly MyApplication evergineApplication;

        private int keyCounter = 1;

        private readonly MainViewModel _viewModel;

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();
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
            //    ShowPopupAsync comes from CommunityToolkit.Maui.
            var result = await this.ShowPopupAsync(popup);

            // 3. If the user clicked Cancel, result is null — do nothing.
            if (result is not DEAInputModel inputs)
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
    }
}
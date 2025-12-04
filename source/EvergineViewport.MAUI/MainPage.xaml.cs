using EvergineViewport;
using EvergineViewport.MAUI.ViewModels;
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

        // Example: button to add or update an STL
        private async void OnPickStlClicked(object sender, EventArgs e)
        {
            try
            {
                // 1. Define the file type (Optional: restricts to .stl only)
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

                // 2. Open the File Picker
                var results = await FilePicker.Default.PickMultipleAsync(options);

                if (results != null)
                {
                    foreach (var result in results)
                    {
                        // 3. Get the path
                        string fullPath = result.FullPath;

                        // Update the UI so the user sees what they picked
                        SelectedPathLabel.Text = result.FileName;
                        SelectedPathLabel.TextColor = Colors.White;

                        // 4. Call your existing logic to actually load the model
                        // (Assuming you have a method that takes the path string)
                        LoadStlModel(fullPath);
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle errors (like user cancelling or permission issues)
                Console.WriteLine($"Error picking file: {ex.Message} {e.ToString()}");
            }
        }

        // Example of how you might pass it to your Evergine logic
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
            var key = PathToRemoveEntry.Text;
            if (string.IsNullOrWhiteSpace(key))
                return;

            evergineApplication.ViewerScene.RemoveModel(key);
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
    }
}
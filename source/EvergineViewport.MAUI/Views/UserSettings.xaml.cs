namespace EvergineViewport.MAUI.Views;

public partial class UserSettings : ContentView
{
	public UserSettings()
	{
		InitializeComponent();
	}

    private void OnGenerateIsosurfacesClicked(object sender, EventArgs e)
    {
		Console.WriteLine("Generate Isosurfaces button clicked!");
    }
}
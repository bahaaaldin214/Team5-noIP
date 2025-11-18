namespace HipProcessMaui
{
    public partial class App : Application
    {

        public App(MainPage mainPage)
        {
            InitializeComponent();

            // Set the startup page
            MainPage = mainPage;
        }

    }
}
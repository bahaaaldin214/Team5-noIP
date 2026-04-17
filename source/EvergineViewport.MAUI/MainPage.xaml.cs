using EvergineViewport.MAUI.Models;
using EvergineViewport.MAUI.Services;
using EvergineViewport.MAUI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Main
{
    public partial class MainPage : ContentPage
    {
        private readonly PatientListViewModel _viewModel;
        private readonly IServiceProvider _serviceProvider;

        public MainPage(PatientListViewModel viewModel, IServiceProvider serviceProvider)
        {
            InitializeComponent();
            _viewModel = viewModel;
            _serviceProvider = serviceProvider;
            BindingContext = _viewModel;
            PatientsCollectionView.ItemsSource = _viewModel.Patients;
        }

        private async void OnCreatePatientClicked(object sender, EventArgs e)
        {
            string? patientName = await DisplayPromptAsync(
                title: "New Patient",
                message: "Enter patient name or ID",
                accept: "Create",
                cancel: "Cancel",
                placeholder: "e.g. Patient_001");

            if (string.IsNullOrWhiteSpace(patientName))
            {
                return;
            }

            _viewModel.CreatePatient(patientName);
        }

        private async void OnPatientSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not PatientModel patient)
            {
                return;
            }

            _viewModel.SetActivePatient(patient);
            ((CollectionView)sender).SelectedItem = null;
            var workflowPage = _serviceProvider.GetRequiredService<WorkflowPage>();
            await Navigation.PushAsync(workflowPage);
        }
    }
}

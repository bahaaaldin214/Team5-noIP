using CommunityToolkit.Maui.Extensions;
using DEAPlanningStudio.MAUI.Models;
using DEAPlanningStudio.MAUI.ViewModels;
using DEAPlanningStudio.MAUI.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.InteropServices;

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
            var popup = new PatientFormPopup();
            await this.ShowPopupAsync(popup);
            var input = popup.InputResult;
            if (input == null)
            {
                return;
            }

            try
            {
                _viewModel.CreatePatient(input.Name, input.BodyWeightKg);
                PatientsCollectionView.ItemsSource = null;
                PatientsCollectionView.ItemsSource = _viewModel.Patients;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Create Patient Failed", ex.Message, "OK");
            }
        }

        private async void OnPatientRowTapped(object sender, Microsoft.Maui.Controls.TappedEventArgs e)
        {
            if (TryGetPatientFromGestureSender(sender) is not PatientModel patient)
            {
                return;
            }

            _viewModel.SetActivePatient(patient);
            var workflowPage = _serviceProvider.GetRequiredService<WorkflowPage>();
            await Navigation.PushAsync(workflowPage);
        }

        private void OnPatientRowPointerEntered(object sender, Microsoft.Maui.Controls.PointerEventArgs e)
        {
            if (TryGetFrameFromGestureSender(sender) is not Frame frame)
            {
                return;
            }

            frame.BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                ? Color.FromArgb("#273244")
                : Color.FromArgb("#EEF5FF");
            SetRowCursor(true);
        }

        private void OnPatientRowPointerExited(object sender, Microsoft.Maui.Controls.PointerEventArgs e)
        {
            if (TryGetFrameFromGestureSender(sender) is not Frame frame)
            {
                return;
            }

            frame.BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                ? Color.FromArgb("#1E1E1E")
                : Colors.White;
            SetRowCursor(false);
        }

        private async void OnEditPatientClicked(object sender, EventArgs e)
        {
            if (sender is not Button button || button.BindingContext is not PatientModel patient)
            {
                return;
            }

            var popup = new PatientFormPopup(patient);
            await this.ShowPopupAsync(popup);
            var input = popup.InputResult;
            if (input == null)
            {
                return;
            }

            _viewModel.UpdatePatient(patient, input.Name, input.MRN, input.BodyWeightKg);
            PatientsCollectionView.ItemsSource = null;
            PatientsCollectionView.ItemsSource = _viewModel.Patients;
        }

        private async void OnDeletePatientClicked(object sender, EventArgs e)
        {
            if (sender is not Button button || button.BindingContext is not PatientModel patient)
            {
                return;
            }

            bool confirm = await DisplayAlert(
                "Delete Patient",
                $"Delete '{patient.Name}' and all related sessions/results?",
                "Delete",
                "Cancel");
            if (!confirm)
            {
                return;
            }

            PatientsCollectionView.ItemsSource = null;
            _viewModel.DeletePatient(patient);
            PatientsCollectionView.ItemsSource = _viewModel.Patients;
        }

        private static Frame? TryGetFrameFromGestureSender(object sender)
        {
            if (sender is Frame directFrame)
            {
                return directFrame;
            }

            if (sender is Element element)
            {
                Element? current = element;
                while (current != null)
                {
                    if (current is Frame frame)
                    {
                        return frame;
                    }

                    current = current.Parent;
                }
            }

            return null;
        }

        private static PatientModel? TryGetPatientFromGestureSender(object sender)
        {
            if (sender is BindableObject bindable && bindable.BindingContext is PatientModel directPatient)
            {
                return directPatient;
            }

            if (TryGetFrameFromGestureSender(sender) is Frame frame)
            {
                return frame.BindingContext as PatientModel;
            }

            return null;
        }

        private static void SetRowCursor(bool isClickable)
        {
#if WINDOWS
            const int IDC_ARROW = 32512;
            const int IDC_HAND = 32649;
            IntPtr cursorHandle = LoadCursor(IntPtr.Zero, isClickable ? IDC_HAND : IDC_ARROW);
            if (cursorHandle != IntPtr.Zero)
                SetCursor(cursorHandle);
#endif
        }

#if WINDOWS
        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr hCursor);
#endif
    }
}


using CommunityToolkit.Mvvm.ComponentModel;
using EvergineViewport.MAUI.Models;
using EvergineViewport.MAUI.Services;
using System.Collections.ObjectModel;

namespace EvergineViewport.MAUI.ViewModels
{
    public partial class PatientListViewModel : ObservableObject
    {
        public ObservableCollection<PatientModel> Patients => PatientManager.Instance.Patients;

        public void CreatePatient(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            PatientManager.Instance.CreatePatient(name.Trim(), mrn: string.Empty);
        }

        public void SetActivePatient(PatientModel patient)
        {
            PatientManager.Instance.ActivePatient = patient;
            PatientManager.Instance.ActiveSession = patient.Sessions.FirstOrDefault()
                ?? PatientManager.Instance.CreateSession(patient.Id, "Initial Session");
        }
    }
}

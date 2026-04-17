using CommunityToolkit.Mvvm.ComponentModel;
using DEAPlanningStudio.MAUI.Models;
using DEAPlanningStudio.MAUI.Services;
using System.Collections.ObjectModel;

namespace DEAPlanningStudio.MAUI.ViewModels
{
    public partial class PatientListViewModel : ObservableObject
    {
        public ObservableCollection<PatientModel> Patients => PatientManager.Instance.Patients;

        public void CreatePatient(string name, double bodyWeightKg)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            PatientManager.Instance.CreatePatient(name.Trim(), mrn: string.Empty, bodyWeightKg);
        }

        public void SetActivePatient(PatientModel patient)
        {
            PatientManager.Instance.ActivePatient = patient;
            PatientManager.Instance.ActiveSession = patient.Sessions.FirstOrDefault()
                ?? PatientManager.Instance.CreateSession(patient.Id, "Initial Session");
        }

        public void UpdatePatient(PatientModel patient, string name, string mrn, double bodyWeightKg)
        {
            PatientManager.Instance.UpdatePatient(patient, name, mrn, bodyWeightKg);
        }

        public void DeletePatient(PatientModel patient)
        {
            PatientManager.Instance.DeletePatient(patient);
        }
    }
}


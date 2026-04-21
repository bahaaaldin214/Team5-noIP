using System.Collections.ObjectModel;
using System.Numerics;
using CommunityToolkit.Mvvm.ComponentModel;
using DEAPlanningStudio;

namespace DEAPlanningStudio.MAUI.Models
{
    // C# Mirror of the C++ data structures
    public partial class MeshModel : ObservableObject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string FilePath { get; set; }

        public MeshRole? Role { get; set; }
        public string SceneKey => Role?.ToString() ?? Name;

        [ObservableProperty]
        private Button? actionButton;

        [ObservableProperty]
        private StlModel? stlModel;

        [ObservableProperty]
        private bool isVisible = true;

        [ObservableProperty]
        private Vector3 center = Vector3.Zero;

        [ObservableProperty]
        private Matrix4x4 transform = Matrix4x4.Identity;

        partial void OnIsVisibleChanged(bool value)
        {
            if (stlModel != null)
            {
                stlModel.IsVisible = value;
            }
        }

        partial void OnCenterChanged(Vector3 value)
        {
            if (stlModel != null)
            {
                stlModel.Center = new global::Evergine.Mathematics.Vector3(value.X, value.Y, value.Z);
            }
        }

        partial void OnStlModelChanged(StlModel? value)
        {
            if (value == null)
            {
                return;
            }

            IsVisible = value.IsVisible;
            Center = new Vector3(value.Center.X, value.Center.Y, value.Center.Z);
        }
    }

    public partial class SessionModel : ObservableObject
    {
        public int Id { get; set; }
        public string Name { get; set; } // e.g., "Pre-Op"
        public ObservableCollection<MeshModel> Meshes { get; set; } = new();

        // MATLAB Pipeline Properties
        public string WorkingFolder { get; set; } = "";
        public string CaseName { get; set; } = "";
        public int Laterality { get; set; } = 1; // 1: Left, 2: Right, etc.
        public int PreOpOrPostOp { get; set; } = 1; // 1: Pre, 2: Post

        // --- Added for hierarchical state management ---
        public bool IsLeftSide => Laterality == 1;
        public bool IsPostOp => PreOpOrPostOp == 2;
        public Stack<int> UndoStack { get; } = new();

        [ObservableProperty]
        private int currentStepIndex = 0;

        // DEA Configuration
        public DEAInputModel DEAInput { get; set; } = new();

        [ObservableProperty]
        private string currentStep = "Not Started";
    }

    public partial class PatientModel : ObservableObject
    {
        public int Id { get; set; }

        [ObservableProperty]
        private string name = string.Empty;

        [ObservableProperty]
        private string mrn = string.Empty;

        [ObservableProperty]
        private double bodyWeight;

        public string MRN
        {
            get => Mrn;
            set => Mrn = value;
        }

        public ObservableCollection<SessionModel> Sessions { get; set; } = new(); //pre op, post op, threads if we get to it. Although in one of the meeting we found out that realistically only one session per patient would be ran 

        [ObservableProperty]
        private string currentStep = "Not Started";
    }}


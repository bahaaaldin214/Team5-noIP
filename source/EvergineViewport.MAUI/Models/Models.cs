using System.Collections.ObjectModel;
using System.Numerics;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EvergineViewport.MAUI.Models
{
    // C# Mirror of the C++ data structures
    public partial class MeshModel : ObservableObject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string FilePath { get; set; }

        [ObservableProperty]
        private bool isVisible = true;

        [ObservableProperty]
        private Matrix4x4 transform = Matrix4x4.Identity;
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

        // DEA Configuration
        public DEAInputModel DEAInput { get; set; } = new();

        [ObservableProperty]
        private string currentStep = "Not Started";
    }

    public partial class PatientModel : ObservableObject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string MRN { get; set; }

        // FUTURE: BodyWeight should probably move here from DEAInputModel 
        // as it is a patient characteristic, not a session/algorithm parameter.

        public ObservableCollection<SessionModel> Sessions { get; set; } = new(); //pre op, post op, threads if we get to it. Although in one of the meeting we found out that realistically only one session per patient would be ran 

        [ObservableProperty]
        private string currentStep = "Not Started";
    }}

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

    public class SessionModel : ObservableObject
    {
        public int Id { get; set; }
        public string Name { get; set; } // e.g., "Pre-Op"
        public ObservableCollection<MeshModel> Meshes { get; set; } = new();
    }

    public class PatientModel : ObservableObject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string MRN { get; set; }
        public ObservableCollection<SessionModel> Sessions { get; set; } = new(); //pre op, post op, threads if we get to it 
    }
}
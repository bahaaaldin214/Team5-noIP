global using Button = Microsoft.Maui.Controls.Button;
global using View = Microsoft.Maui.Controls.View;

namespace Microsoft.Maui.Controls
{
    public class Button { }
    public class View { }
}

namespace DEAPlanningStudio.MAUI.Models
{
    public class DEAInputModel { }
}

namespace Evergine.Mathematics
{
    public struct Vector3 
    { 
        public float X; public float Y; public float Z; 
        public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }
        
        public static implicit operator System.Numerics.Vector3(Vector3 v) => new System.Numerics.Vector3(v.X, v.Y, v.Z);
    }
}

namespace DEAPlanningStudio
{
    public class StlModel 
    {
        public bool IsVisible { get; set; }
        public System.Numerics.Vector3 Center { get; set; }
        public System.Numerics.Matrix4x4 Transform { get; set; }
        
        public StlModel(System.Collections.Generic.List<System.Numerics.Vector3> v, System.Collections.Generic.List<System.Numerics.Vector3> n, System.Numerics.Vector3 c, float r) {}
    }
}

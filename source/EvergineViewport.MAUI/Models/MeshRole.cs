namespace EvergineViewport.MAUI.Models
{
    /// <summary>
    /// Identifies which anatomical structure an STL mesh represents.
    ///
    /// When the user loads an STL file, they are asked to assign one of
    /// these roles to it. The pipeline then uses this role to decide which
    /// meshes to show in the 3D viewer at each step.
    ///
    /// Role              | Anatomy
    /// ------------------|----------------------------------------
    /// OpPelvis          | Operative-side pelvis bone
    /// OpFemur           | Operative-side femur bone
    /// ContraPelvis      | Contra-lateral (non-op) pelvis
    /// ContraFemur       | Contra-lateral femur
    /// OpPelvisCart      | Operative pelvis articular cartilage
    /// OpFemurCart       | Operative femur articular cartilage
    /// PaoFragment       | Isolated PAO osteotomy fragment
    /// Other             | Any mesh that doesn't fit above (always shown)
    /// </summary>
    public enum MeshRole
    {
        Unknown      = 0,
        OpPelvis     = 1,
        OpFemur      = 2,
        ContraPelvis = 3,
        ContraFemur  = 4,
        OpPelvisCart = 5,
        OpFemurCart  = 6,
        PaoFragment  = 7,
        Other        = 8,
    }
}

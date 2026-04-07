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
    /// PelvisSubchon     | Subchondral portion of pelvis
    /// FemurSubchon      | Subchondral portion of femur
    /// RegionalSubchon   | Subchondral regional bone
    /// Other             | Any mesh that doesn't fit above (always shown)
    /// </summary>
    public enum MeshRole
    {
        Unknown         = 0,
        PelvisSubchon   = 1,
        FemurSubchon    = 2,
        RegionalSubchon = 3,
        Other           = 4,
    }
}

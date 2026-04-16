namespace EvergineViewport.MAUI.Models
{
    /// <summary>
    /// Identifies which anatomical structure an STL mesh represents.
    ///
    /// When the user loads an STL file, they are asked to assign one of
    /// these roles to it. The pipeline then uses this role to decide which
    /// meshes to show in the 3D viewer at each step, and to route each
    /// file to the correct C++ / MATLAB parameter slot.
    ///
    /// Role              | Anatomy                          | C++ parameter
    /// ------------------|----------------------------------|---------------
    /// Femur             | Full femur surface               | fileNameF
    /// FemurSubchon      | Femur subchondral bone           | fileNameFSB
    /// FemurCartilage    | Femur cartilage                  | fileNameFC
    /// Pelvis            | Full pelvis surface              | fileNameP
    /// PelvisSubchon     | Pelvis subchondral bone          | fileNamePSB
    /// PelvisCartilage   | Pelvis cartilage                 | fileNamePC
    /// RegionalSubchon   | Regional subchondral bone        | (optional)
    /// Other             | Any mesh that doesn't fit above  | (ignored)
    ///
    /// IMPORTANT: The enum value names must stay in sync with the mesh-name
    /// lookup strings in pao_core.cpp, because C# registers each mesh under
    /// role.ToString() and C++ looks meshes up by that string.
    /// </summary>
    public enum MeshRole
    {
        Unknown         = 0,
        Femur           = 1,   // Full femur surface        → C++ fileNameF
        FemurSubchon    = 2,   // Femur subchondral bone    → C++ fileNameFSB
        FemurCartilage  = 3,   // Femur cartilage           → C++ fileNameFC
        Pelvis          = 4,   // Full pelvis surface       → C++ fileNameP
        PelvisSubchon   = 5,   // Pelvis subchondral bone   → C++ fileNamePSB
        PelvisCartilage = 6,   // Pelvis cartilage          → C++ fileNamePC
        RegionalSubchon = 7,   // Regional subchondral bone → (optional extra)
        Other           = 8,   // Any mesh that doesn't fit → (ignored by DEA)
    }
}

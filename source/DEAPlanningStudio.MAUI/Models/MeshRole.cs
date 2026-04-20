namespace DEAPlanningStudio.MAUI.Models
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

        // Left Side
        LeftFemurSubchon    = 10,
        LeftPelvisSubchon   = 11,
        LeftRegionalSubchon = 12,

        // Right Side
        RightFemurSubchon   = 20,
        RightPelvisSubchon  = 21,
        RightRegionalSubchon = 22,

        // Generic / Legacy
        Femur           = 1,
        FemurSubchon    = 2,
        FemurCartilage  = 3,
        Pelvis          = 4,
        PelvisSubchon   = 5,
        PelvisCartilage = 6,
        RegionalSubchon = 7,
        Other           = 8,
    }
}


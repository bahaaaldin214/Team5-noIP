using DEAPlanningStudio.MAUI.Models;
using System.Collections.Generic;

namespace Main.Config
{
    public static class PipelineConfig
    {
        /// <summary>
        /// Defines which mesh roles should be VISIBLE in the 3D viewer at
        /// each pipeline step. Index matches pipelineSteps array.
        /// </summary>
        public static readonly MeshRole[]?[] StepVisibility =
        {
            // 0 - Load surfaces:               show everything that's been loaded
            null,
            // 1 - Session Metadata:            show all bone components
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
            // 2 - Cartilage projection:        bone + cartilage on operative side
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
            // 3 - Alignment:                   pelvis and femur alignment
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.RightPelvisSubchon, MeshRole.PelvisSubchon 
            },
            // 4 - Cut PAO fragment:            pelvis + the fragment being cut
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon 
            },
            // 5 - Run DEA:                     full operative side
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon 
            },
            // 6 - Calculate overexposures:     cartilage + fragment
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
            // 7 - Regional contact stresses:   show everything
            new[] { 
                MeshRole.LeftPelvisSubchon, MeshRole.LeftFemurSubchon, MeshRole.LeftRegionalSubchon,
                MeshRole.RightPelvisSubchon, MeshRole.RightFemurSubchon, MeshRole.RightRegionalSubchon,
                MeshRole.PelvisSubchon, MeshRole.FemurSubchon, MeshRole.RegionalSubchon 
            },
        };

        public static readonly Dictionary<string, ActionStepState> ActionStepMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GenerateIsosurfaces"] = new ActionStepState(0, false),
            ["LoadSurfaces"] = new ActionStepState(0, true),
            ["InitialCartilageProjection"] = new ActionStepState(2, false),
            ["CartilageSmoothing"] = new ActionStepState(2, true),
            ["PelvisAlignment"] = new ActionStepState(3, false),
            ["FemurAlignment"] = new ActionStepState(3, true),
            ["PAO_Cut"] = new ActionStepState(4, true),
            ["DEARun"] = new ActionStepState(5, true),
            ["OverExposure"] = new ActionStepState(6, true),
            ["GenerateRegionalSubchondralBone"] = new ActionStepState(7, true),
        };
    }
}

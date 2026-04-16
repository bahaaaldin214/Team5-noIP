// DEAInputModel.cs
// Location in project: EvergineViewport.MAUI/Models/DEAInputModel.cs
//
// This is a simple "data bag" — it just holds the values the user
// typed into the popup so they can be passed to the C++ layer later.

namespace EvergineViewport.MAUI.Models
{
    public class DEAInputModel
    {
        // ── REQUIRED FIELD ───────────────────────────────────────────
        // The patient's body weight in kilograms.
        // This is the only thing a clinical user needs to provide.
        public double BodyWeight { get; set; }

        // ── ADVANCED FIELDS (shown only when toggle is ON) ───────────
        // These all have sensible research defaults so the app works
        // even if the user never touches them.

        // AP Spring: stiffness of the spring resisting
        // anterior-posterior pelvis movement. Unit: N/mm
        public double APSpring { get; set; } = 5000.0;

        // ML Spring: stiffness of the spring resisting
        // medial-lateral pelvis movement. Unit: N/mm
        public double MLSpring { get; set; } = 5000.0;

        // Tolerance: how "close to zero" the solver needs to get
        // before it considers the answer converged.
        // Smaller = more precise but slower.
        public double Tolerance { get; set; } = 1e-6;

        // Iterations: maximum number of solver steps before giving up.
        public int Iterations { get; set; } = 100;

        // GaitParams: which published gait loading dataset to use.
        // "Bergmann" and "Harris" are the two sets in the original
        // MATLAB code. "Custom" would let a researcher supply their own.
<<<<<<< HEAD
        public string GaitParams { get; set; } = "Bergmann";

        // MaxStep: maximum step size the optimizer is allowed to take
        // in a single Newton iteration. Smaller = more stable but slower.
        public double MaxStep { get; set; } = 0.01;

        // Epsilon: small perturbation used for numerical gradient approximation
        // inside the MATLAB solver. Smaller = more accurate gradient but may
        // introduce numerical noise near machine precision.
        public double Epsilon { get; set; } = 1e-6;
=======
        public string GaitParams { get; set; } = "Harris";
>>>>>>> main
    }
}

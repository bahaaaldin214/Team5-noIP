// Code-behind for the bone assignment popup (Step 0 of the pipeline).
//
// How it works:
//   1. Constructor receives the chosen directory path + list of .stl file paths.
//   2. BuildRows() creates one UI row for every required MeshRole.
//      Each row has a bold label and a Picker drop-down populated with
//      "— Not assigned —" followed by each .stl file name.
//   3. TryAutoMatch() tries to guess the right file for each role based on
//      keywords in the file name (e.g. "pelvis" → OpPelvis).
//   4. When Confirm is clicked, OnConfirmClicked() reads every Picker, builds
//      a Dictionary<MeshRole, string> (role → full path) and returns it via
//      Close() so the caller (MainPage.xaml.cs) can load each file.
//   5. Cancel returns null → caller does nothing.


using CommunityToolkit.Maui.Views;
using EvergineViewport.MAUI.Models;
 
namespace EvergineViewport.MAUI.Views
{
    public partial class StlDirectoryPickerPopup : Popup
    {
        // ── Public result ────────────────────────────────────────────────────
        //
        // Filled by OnConfirmClicked(). The caller reads this immediately after
        // ShowPopupAsync() returns.
        //   Key   = MeshRole enum value (which bone)
        //   Value = full absolute path of the assigned STL file
        //
        public Dictionary<MeshRole, string>? AssignmentResult { get; private set; }
 
        // ── Internal state ───────────────────────────────────────────────────
        private readonly string   _directoryPath;
        private readonly string[] _fileNames;  // just the base names (for display)
 
        // One entry per bone row; used by OnConfirmClicked to read selections.
        private readonly List<(MeshRole Role, Picker Picker)> _rows = new();
 
        // ── Required bone categories ─────────────────────────────────────────
        //
        // These are the bones the popup will show a row for.
        // "Other" is intentionally excluded: it doesn't need a file assignment.
        //
        private static readonly (MeshRole Role, string Label)[] _boneComponents =
        {
            (MeshRole.OpPelvis,     "Operative Pelvis"),
            (MeshRole.OpFemur,      "Operative Femur"),
            (MeshRole.ContraPelvis, "Contra-lateral Pelvis"),
            (MeshRole.ContraFemur,  "Contra-lateral Femur"),
            (MeshRole.OpPelvisCart, "Operative Pelvis Cartilage"),
            (MeshRole.OpFemurCart,  "Operative Femur Cartilage"),
            (MeshRole.PaoFragment,  "PAO Fragment"),
        };
 
        // ── Constructor ──────────────────────────────────────────────────────
        //
        // Called by MainPage.xaml.cs after the folder is picked and scanned.
        //   directoryPath : full path to the folder the user chose
        //   stlFilePaths  : full paths of every .stl file found in that folder
        //
        public StlDirectoryPickerPopup(string directoryPath, IEnumerable<string> stlFilePaths)
        {
            InitializeComponent();
 
            _directoryPath = directoryPath;
 
            // Sort file names alphabetically so the picker list is predictable.
            _fileNames = stlFilePaths
                .Select(p => System.IO.Path.GetFileName(p))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToArray();
 
            // Show the folder path at the top of the popup.
            DirectoryLabel.Text = $"Directory: {directoryPath}";
 
            BuildRows();
        }
 
        // ── BuildRows ────────────────────────────────────────────────────────
        //
        // Creates one visual row for every entry in _boneComponents.
        // Each row looks like:
        //
        //   [Bold label: "Operative Pelvis"]
        //   [Picker ▼ ]  ← grey bg when unassigned, light green bg when assigned
        //   ─────────────────────────────────────
        //
        // Background color change (grey → green) gives the user clear confirmation
        // that their selection was registered, fixing the invisible-white-picker issue.
        //
        private void BuildRows()
        {
            // Index 0  = "— Not assigned —"  (no file selected)
            // Index 1+ = one file name each
            var options = new List<string> { "— Not assigned —" };
            options.AddRange(_fileNames);
 
            foreach (var (role, label) in _boneComponents)
            {
                // ── Row container ─────────────────────────────────────────
                var rowLayout = new VerticalStackLayout { Spacing = 4 };
 
                // Bold bone name label
                rowLayout.Add(new Label
                {
                    Text           = label,
                    FontSize       = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor      = Color.FromArgb("#0d0d0d"),
                });
 
                // ── Picker ────────────────────────────────────────────────
                // Grey background (#EDEDEC) distinguishes it from the white
                // popup background so it's obvious it's a tappable control.
                // Turns light green once a file is selected.
                var picker = new Picker
                {
                    Title           = "Select file ▼",
                    BackgroundColor = Color.FromArgb("#ededecba"),
                    ItemsSource     = new List<string>(options),
                };
 
                // Auto-match and apply initial background
                int autoIndex = TryAutoMatch(role, _fileNames);
                picker.SelectedIndex  = autoIndex;
                picker.BackgroundColor = autoIndex > 0
                    ? Color.FromArgb("#baffc0")   // light green — already matched
                    : Color.FromArgb("#ededecba");   // grey — unassigned
 
                // Grey → green when user picks a file; green → grey if cleared
                picker.SelectedIndexChanged += (s, e) =>
                {
                    picker.BackgroundColor = picker.SelectedIndex > 0
                        ? Color.FromArgb("#67df71")  // light green — assigned
                        : Color.FromArgb("#ededecba");  // grey — unassigned
                };
 
                rowLayout.Add(picker);
 
                // Thin divider between bone rows
                rowLayout.Add(new BoxView
                {
                    HeightRequest   = 1,
                    BackgroundColor = Color.FromArgb("#5b5b5b"),
                    Margin          = new Thickness(0, 6, 0, 0),
                });
 
                BoneRowsContainer.Add(rowLayout);
                _rows.Add((role, picker));
            }
        }
 
        // ── TryAutoMatch ─────────────────────────────────────────────────────
        //
        // Scans the file names for keywords associated with the given role.
        // Returns the 1-based picker index if a match is found, or 0 otherwise.
        // (Index 0 in the picker is "— Not assigned —", so a real file starts at 1.)
        //
        // Example:
        //   "L_Pelvis.stl"  → matches OpPelvis  → returns 1 (or its 1-based index)
        //   "R_Femur.stl"   → matches OpFemur   → returns N
        //   "fragment.stl"  → matches PaoFragment
        //
        private static int TryAutoMatch(MeshRole role, string[] fileNames)
        {
            // Keywords to look for in file names, ordered from most to least specific.
            string[] keywords = role switch
            {
                MeshRole.OpPelvis     => new[] { "op_pelvis", "oppelvis", "pelvis" },
                MeshRole.OpFemur      => new[] { "op_femur",  "opfemur",  "femur"  },
                MeshRole.ContraPelvis => new[] { "contra_pelvis", "contrapelvis", "contra" },
                MeshRole.ContraFemur  => new[] { "contra_femur",  "contrafemur"           },
                MeshRole.OpPelvisCart => new[] { "pelvis_cart", "pelviscart", "pcart" },
                MeshRole.OpFemurCart  => new[] { "femur_cart",  "femurcart",  "fcart" },
                MeshRole.PaoFragment  => new[] { "pao", "fragment", "frag" },
                _                     => Array.Empty<string>(),
            };
 
            for (int i = 0; i < fileNames.Length; i++)
            {
                string lower = fileNames[i].ToLowerInvariant();
                if (keywords.Any(kw => lower.Contains(kw)))
                    return i + 1; // +1 because index 0 is "— Not assigned —"
            }
 
            return 0; // no match → leave as "Not assigned"
        }
 
        // ── Cancel ───────────────────────────────────────────────────────────
<<<<<<< HEAD
        private async void OnCancelClicked(object sender, EventArgs e)
        {
            AssignmentResult = null;
            await CloseAsync(); // null signals "user cancelled" to the caller
=======
        private void OnCancelClicked(object sender, EventArgs e)
        {
            AssignmentResult = null;
            Close(null); // null signals "user cancelled" to the caller
>>>>>>> d8054c5d3adfb2f1dba5a6e38e3322ee7d35002c
        }
 
        // ── Confirm ──────────────────────────────────────────────────────────
        //
        // Reads every Picker:
        //   SelectedIndex == 0  → "Not assigned", skip this bone
        //   SelectedIndex >= 1  → _fileNames[index - 1] is the chosen file
        //
        // Validation: at least one bone must be assigned before we close.
        //
<<<<<<< HEAD
        private async void OnConfirmClicked(object sender, EventArgs e)
=======
        private void OnConfirmClicked(object sender, EventArgs e)
>>>>>>> d8054c5d3adfb2f1dba5a6e38e3322ee7d35002c
        {
            var result   = new Dictionary<MeshRole, string>();
            bool anyAssigned = false;
 
            foreach (var (role, picker) in _rows)
            {
                if (picker.SelectedIndex > 0) // 0 = "Not assigned"
                {
                    string fileName = _fileNames[picker.SelectedIndex - 1];
                    string fullPath = System.IO.Path.Combine(_directoryPath, fileName);
                    result[role]    = fullPath;
                    anyAssigned     = true;
                }
            }
 
            if (!anyAssigned)
            {
                // Keep the popup open and show a red message.
                ErrorLabel.Text      = "Please assign at least one STL file to a bone category.";
                ErrorLabel.IsVisible = true;
                return;
            }
 
            ErrorLabel.IsVisible = false;
            AssignmentResult     = result;
<<<<<<< HEAD
            await CloseAsync();
=======
>>>>>>> d8054c5d3adfb2f1dba5a6e38e3322ee7d35002c
 
            // Pass the dictionary back to the caller via Close().
            // MainPage.xaml.cs receives this in: var assignments = popup.AssignmentResult;
        }
    }
}

using CommunityToolkit.Maui.Views;
using DEAPlanningStudio.MAUI.Models;

namespace DEAPlanningStudio.MAUI.Views
{
    public class RoleDefinition
    {
        public MeshRole Role { get; }
        public string DisplayName { get; }
        public string[] RequiredKeywords { get; }
        public string[] ExcludedKeywords { get; }

        public RoleDefinition(MeshRole role, string displayName, string[] required, string[] excluded)
        {
            Role = role;
            DisplayName = displayName;
            RequiredKeywords = required;
            ExcludedKeywords = excluded;
        }

        public bool IsMatch(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            
            bool hasAllRequired = RequiredKeywords.All(kw => lower.Contains(kw));
            bool hasAnyExcluded = ExcludedKeywords.Any(kw => lower.Contains(kw));

            return hasAllRequired && !hasAnyExcluded;
        }
    }

    public class PickerResult
    {
        public Dictionary<MeshRole, string> MeshAssignments { get; } = new();
        public bool IsLeftSide { get; set; }
        public bool IsPreOp { get; set; }
    }

    public partial class StlDirectoryPickerPopup : Popup
    {
        public PickerResult? Result { get; private set; }

        private readonly string _directoryPath;
        private readonly List<string> _availableFiles;
        private readonly List<BoneAssignmentRow> _rows = new();

        private static readonly List<RoleDefinition> RoleDefinitions = new()
        {
            // LEFT SIDE
            new RoleDefinition(MeshRole.LeftPelvisSubchon, "Pelvic Subchondral Bone", 
                required: new[] { "pelvis", "left" }, 
                excluded: new[] { "cart", "pao" }),
                
            new RoleDefinition(MeshRole.LeftFemurSubchon, "Femoral Subchondral Bone", 
                required: new[] { "femur", "left" }, 
                excluded: new[] { "cart", "neck" }),
                
            new RoleDefinition(MeshRole.LeftRegionalSubchon, "Regional Subchondral Bone", 
                required: new[] { "regional", "left" }, 
                excluded: new[] { "cart", "pao" }),

            // RIGHT SIDE
            new RoleDefinition(MeshRole.RightPelvisSubchon, "Pelvic Subchondral Bone", 
                required: new[] { "pelvis", "right" }, 
                excluded: new[] { "cart", "pao" }),
                
            new RoleDefinition(MeshRole.RightFemurSubchon, "Femoral Subchondral Bone", 
                required: new[] { "femur", "right" }, 
                excluded: new[] { "cart", "neck" }),
                
            new RoleDefinition(MeshRole.RightRegionalSubchon, "Regional Subchondral Bone", 
                required: new[] { "regional", "right" }, 
                excluded: new[] { "cart", "pao" })
        };

        public StlDirectoryPickerPopup(string directoryPath, IEnumerable<string> stlFilePaths)
        {
            InitializeComponent();

            _directoryPath = directoryPath;
            _availableFiles = stlFilePaths
                .Select(System.IO.Path.GetFileName)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList()!;

            DirectoryLabel.Text = $"Directory: {directoryPath}";

            BuildUI();
            PerformAutoMatch();
        }

        private void BuildUI()
        {
            var options = new List<string> { "— Not assigned —" };
            options.AddRange(_availableFiles);

            foreach (var def in RoleDefinitions)
            {
                var row = new BoneAssignmentRow(def, options);
                row.Dropdown.SelectedIndexChanged += OnSelectionChanged;
                
                if (def.Role.ToString().StartsWith("Left"))
                {
                    LeftBoneRowsContainer.Add(row.Layout);
                }
                else
                {
                    RightBoneRowsContainer.Add(row.Layout);
                }
                _rows.Add(row);
            }
        }

        private void PerformAutoMatch()
        {
            var assignedFiles = new HashSet<string>();

            foreach (var row in _rows)
            {
                foreach (var file in _availableFiles)
                {
                    if (!assignedFiles.Contains(file) && row.Definition.IsMatch(file))
                    {
                        row.SetSelection(file);
                        assignedFiles.Add(file);
                        break; 
                    }
                }
            }
        }

        private void OnSelectionChanged(object? sender, EventArgs e)
        {
            if (sender is not Picker changedPicker) return;

            var changedRow = _rows.FirstOrDefault(r => r.Dropdown == changedPicker);
            if (changedRow == null) return;

            string? newlySelectedFile = changedRow.SelectedFile;

            // Enforce exclusive assignment: reset any other row using this file
            if (!string.IsNullOrEmpty(newlySelectedFile))
            {
                foreach (var row in _rows)
                {
                    if (row != changedRow && row.SelectedFile == newlySelectedFile)
                    {
                        row.ClearSelection();
                    }
                }
            }

            foreach (var row in _rows)
            {
                row.UpdateVisuals();
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            Result = null;
            await CloseAsync();
        }

        private async void OnConfirmClicked(object sender, EventArgs e)
        {
            var assignments = new Dictionary<MeshRole, string>();

            foreach (var row in _rows)
            {
                if (!string.IsNullOrEmpty(row.SelectedFile))
                {
                    string fullPath = System.IO.Path.Combine(_directoryPath, row.SelectedFile);
                    assignments[row.Definition.Role] = fullPath;
                }
            }

            if (assignments.Count == 0)
            {
                ErrorLabel.Text = "Please assign at least one STL file to a bone category.";
                ErrorLabel.IsVisible = true;
                return;
            }

            ErrorLabel.IsVisible = false;
            Result = new PickerResult
            {
                IsLeftSide = OperativeLeftRadio.IsChecked,
                IsPreOp = PreOpRadio.IsChecked
            };
            foreach (var kvp in assignments) Result.MeshAssignments[kvp.Key] = kvp.Value;

            await CloseAsync();
        }

        private class BoneAssignmentRow
        {
            public RoleDefinition Definition { get; }
            public Picker Dropdown { get; }
            public VerticalStackLayout Layout { get; }

            public string? SelectedFile => Dropdown.SelectedIndex > 0 ? (string)Dropdown.SelectedItem : null;

            public BoneAssignmentRow(RoleDefinition def, List<string> options)
            {
                Definition = def;

                bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
                Layout = new VerticalStackLayout { Spacing = 4 };
                Layout.Add(new Label
                {
                    Text = def.DisplayName,
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = isDark ? Colors.White : Color.FromArgb("#0d0d0d"),
                });

                Dropdown = new Picker
                {
                    Title = "Select file ▼",
                    BackgroundColor = isDark ? Color.FromArgb("#334155") : Color.FromArgb("#ededecba"),
                    TextColor = isDark ? Colors.White : Colors.Black,
                    ItemsSource = options,
                    SelectedIndex = 0
                };

                Layout.Add(Dropdown);
                Layout.Add(new BoxView
                {
                    HeightRequest = 1,
                    BackgroundColor = isDark ? Color.FromArgb("#475569") : Color.FromArgb("#5b5b5b"),
                    Margin = new Thickness(0, 6, 0, 0),
                });
            }

            public void SetSelection(string fileName)
            {
                int index = ((List<string>)Dropdown.ItemsSource).IndexOf(fileName);
                if (index >= 0)
                {
                    Dropdown.SelectedIndex = index;
                    UpdateVisuals();
                }
            }

            public void ClearSelection()
            {
                Dropdown.SelectedIndex = 0;
                UpdateVisuals();
            }

            public void UpdateVisuals()
            {
                bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
                if (Dropdown.SelectedIndex > 0)
                {
                    Dropdown.BackgroundColor = Color.FromArgb("#67df71");
                    Dropdown.TextColor = Colors.Black; // Green bg always black text for contrast
                }
                else
                {
                    Dropdown.BackgroundColor = isDark ? Color.FromArgb("#334155") : Color.FromArgb("#ededecba");
                    Dropdown.TextColor = isDark ? Colors.White : Colors.Black;
                }
            }
        }
    }
}


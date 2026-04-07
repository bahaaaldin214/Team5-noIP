using CommunityToolkit.Maui.Views;
using EvergineViewport.MAUI.Models;

namespace EvergineViewport.MAUI.Views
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

    public partial class StlDirectoryPickerPopup : Popup
    {
        public Dictionary<MeshRole, string>? AssignmentResult { get; private set; }

        private readonly string _directoryPath;
        private readonly List<string> _availableFiles;
        private readonly List<BoneAssignmentRow> _rows = new();

        private static readonly List<RoleDefinition> RoleDefinitions = new()
        {
            new RoleDefinition(MeshRole.PelvisSubchon, "Pelvic Subchondral Bone", 
                required: new[] { "pelvis" }, 
                excluded: new[] { "contra", "cart", "pao" }),
                
            new RoleDefinition(MeshRole.FemurSubchon, "Femoral Subchondral Bone", 
                required: new[] { "femur" }, 
                excluded: new[] { "contra", "cart", "neck" }),
                
            new RoleDefinition(MeshRole.RegionalSubchon, "Regional Subchondral Bone", 
                required: new[] { "regional" }, 
                excluded: new[] { "cart", "pao" })
        };

        public StlDirectoryPickerPopup(string directoryPath, IEnumerable<string> stlFilePaths)
        {
            InitializeComponent();

            _directoryPath = directoryPath;
            _availableFiles = stlFilePaths
                .Select(System.IO.Path.GetFileName)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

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
                
                BoneRowsContainer.Add(row.Layout);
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
            AssignmentResult = null;
            await CloseAsync();
        }

        private async void OnConfirmClicked(object sender, EventArgs e)
        {
            var result = new Dictionary<MeshRole, string>();

            foreach (var row in _rows)
            {
                if (!string.IsNullOrEmpty(row.SelectedFile))
                {
                    string fullPath = System.IO.Path.Combine(_directoryPath, row.SelectedFile);
                    result[row.Definition.Role] = fullPath;
                }
            }

            if (result.Count == 0)
            {
                ErrorLabel.Text = "Please assign at least one STL file to a bone category.";
                ErrorLabel.IsVisible = true;
                return;
            }

            ErrorLabel.IsVisible = false;
            AssignmentResult = result;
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

                Layout = new VerticalStackLayout { Spacing = 4 };
                Layout.Add(new Label
                {
                    Text = def.DisplayName,
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#0d0d0d"),
                });

                Dropdown = new Picker
                {
                    Title = "Select file ▼",
                    BackgroundColor = Color.FromArgb("#ededecba"),
                    ItemsSource = options
                };

                Layout.Add(Dropdown);
                Layout.Add(new BoxView
                {
                    HeightRequest = 1,
                    BackgroundColor = Color.FromArgb("#5b5b5b"),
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
                Dropdown.BackgroundColor = Dropdown.SelectedIndex > 0
                    ? Color.FromArgb("#67df71")
                    : Color.FromArgb("#ededecba");
            }
        }
    }
}
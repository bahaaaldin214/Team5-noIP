using CommunityToolkit.Maui.Views;
using DEAPlanningStudio.MAUI.Models;
using System.Reflection;

namespace DEAPlanningStudio.MAUI.Views;

public sealed class PatientFormInput
{
    public string Name { get; init; } = string.Empty;
    public string MRN { get; init; } = string.Empty;
    public double BodyWeightKg { get; init; }
}

public partial class PatientFormPopup : Popup
{
    private readonly Dictionary<string, Entry> _entryByProperty = new(StringComparer.Ordinal);
    public PatientFormInput? InputResult { get; private set; }

    public PatientFormPopup(PatientModel? initialPatient = null)
    {
        InitializeComponent();

        bool isEdit = initialPatient != null;
        TitleLabel.Text = isEdit ? "Edit Patient" : "Create Patient";
        SubmitButton.Text = isEdit ? "Save Changes" : "Create";
        BuildDynamicFields(initialPatient);
    }

    private void BuildDynamicFields(PatientModel? initialPatient)
    {
        var editableProperties = new[]
        {
            typeof(PatientModel).GetProperty(nameof(PatientModel.Name), BindingFlags.Public | BindingFlags.Instance)!,
            typeof(PatientModel).GetProperty(nameof(PatientModel.MRN), BindingFlags.Public | BindingFlags.Instance)!,
            typeof(PatientModel).GetProperty(nameof(PatientModel.BodyWeight), BindingFlags.Public | BindingFlags.Instance)!,
        };

        foreach (PropertyInfo property in editableProperties)
        {
            var stack = new VerticalStackLayout { Spacing = 4 };
            stack.Children.Add(new Label
            {
                Text = property.Name == nameof(PatientModel.BodyWeight) ? "BodyWeight (kg)" : property.Name,
                FontAttributes = FontAttributes.Bold,
                TextColor = Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#E5E7EB")
                    : Color.FromArgb("#374151")
            });

            var entry = new Entry
            {
                Keyboard = property.Name == nameof(PatientModel.BodyWeight) ? Keyboard.Numeric : Keyboard.Default,
                Placeholder = property.Name == nameof(PatientModel.BodyWeight) ? "e.g. 70" : $"Enter {property.Name}",
                BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#2A2A2A")
                    : Color.FromArgb("#F3F4F6"),
                TextColor = Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#F9FAFB")
                    : Color.FromArgb("#111827"),
                PlaceholderColor = Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#9CA3AF")
                    : Color.FromArgb("#6B7280"),
            };

            object? value = initialPatient == null ? null : property.GetValue(initialPatient);
            if (value != null)
            {
                entry.Text = property.Name == nameof(PatientModel.BodyWeight)
                    ? Convert.ToDouble(value).ToString("F1")
                    : value.ToString();
            }

            _entryByProperty[property.Name] = entry;
            stack.Children.Add(entry);
            FieldsHost.Children.Add(stack);
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        InputResult = null;
        await CloseAsync();
    }

    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        string name = _entryByProperty[nameof(PatientModel.Name)].Text?.Trim() ?? string.Empty;
        string mrn = _entryByProperty[nameof(PatientModel.MRN)].Text?.Trim() ?? string.Empty;
        string weightText = _entryByProperty[nameof(PatientModel.BodyWeight)].Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowError("Patient name is required.");
            return;
        }

        if (!double.TryParse(weightText, out double weight) || weight <= 0)
        {
            ShowError("Body weight must be a number greater than 0.");
            return;
        }

        ErrorLabel.IsVisible = false;
        InputResult = new PatientFormInput
        {
            Name = name,
            MRN = mrn,
            BodyWeightKg = weight
        };

        await CloseAsync();
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}


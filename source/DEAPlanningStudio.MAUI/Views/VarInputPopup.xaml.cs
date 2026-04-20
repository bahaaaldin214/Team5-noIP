using CommunityToolkit.Maui.Views; // Required for Popup
using DEAPlanningStudio.MAUI.Models;

namespace DEAPlanningStudio.MAUI.Views;

// Changed base class from ContentPage to Popup
public partial class VarInputPopup : Popup
{
    // ── Result Property ──────────────────────────────────────────
    // In CommunityToolkit.Maui v12, CloseAsync() no longer accepts
    // a result argument. Instead we store the result here so the
    // caller can read it after ShowPopupAsync() returns.
    //
    // null  = user cancelled (or popup was dismissed)
    // value = user submitted valid inputs
    public DEAInputModel? InputResult { get; private set; }

    public VarInputPopup()
    {
        InitializeComponent();

        // Pre-select "Bergmann" so the picker always has a value
        // even if the user never touches it.
        GaitParamsPicker.SelectedIndex = 0;
    }

    public VarInputPopup(double initialBodyWeightKg) : this()
    {
        if (initialBodyWeightKg > 0)
        {
            BodyWeightEntry.Text = initialBodyWeightKg.ToString("0.##");
        }
    }

    // ── Toggle Handler ──────────────────────────────────────────
    // Called automatically whenever the Advanced Settings switch
    // is flipped on or off.
    //
    //   e.Value == true  → switch turned ON  → show advanced section
    //   e.Value == false → switch turned OFF → hide advanced section
    //
    private void OnAdvancedToggled(object sender, ToggledEventArgs e)
    {
        AdvancedSection.IsVisible = e.Value;
    }

    // ── Cancel Button ───────────────────────────────────────────
    // User changed their mind. Return null so the caller knows
    // not to start the DEA run.
    private async void OnCancelClicked(object sender, EventArgs e)
    {
        InputResult = null;  // null = "user cancelled"

        // Close the popup
        await CloseAsync();
    }

    // ── Submit Button ────────────────────────────────────────────
    // 1. Validate the required Body Weight field.
    // 2. Read all other fields, falling back to defaults if blank.
    // 3. Pack everything into a DEAInputModel.
    // 4. Return it to the caller via CloseAsync().
    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        // ── Step 1: Validate Body Weight ─────────────────────────
        // TryParse returns false if the text is blank or not a number.
        // We also reject zero or negative weights — those make no sense.
        if (string.IsNullOrWhiteSpace(BodyWeightEntry.Text) ||
            !double.TryParse(BodyWeightEntry.Text, out double bodyWeight) ||
            bodyWeight <= 0)
        {
            // Show the red error message and stop here.
            // The popup stays open so the user can fix the field.
            ErrorLabel.Text = "Please enter a valid body weight greater than 0.";
            ErrorLabel.IsVisible = true;
            return;
        }

        // If validation passed — hide any old error message.
        ErrorLabel.IsVisible = false;

        // ── Step 2: Read advanced fields with fallback defaults ───
        // ParseOrDefault() checks if the field is blank.
        // If blank → use the default. If filled in → use that value.
        var inputs = new DEAInputModel
        {
            BodyWeight = bodyWeight,

            APSpring   = ParseOrDefault(APSpringEntry.Text,   defaultValue: 5000.0),
            MLSpring   = ParseOrDefault(MLSpringEntry.Text,   defaultValue: 5000.0),
            Tolerance  = ParseOrDefault(ToleranceEntry.Text,  defaultValue: 1e-6),
            Iterations = (int)ParseOrDefault(IterationsEntry.Text, defaultValue: 100),
            MaxStep    = ParseOrDefault(MaxStepEntry.Text,    defaultValue: 0.01),
            Epsilon    = ParseOrDefault(EpsilonEntry.Text,    defaultValue: 1e-6),

            // SelectedItem is an object, so we cast to string.
            // The ?? operator means "if null, use Bergmann instead."
            GaitParams = GaitParamsPicker.SelectedItem?.ToString() ?? "Bergmann"
        };

        // ── Step 3: Store result and close ───────────────────────
        // CloseAsync() in v12 takes no result argument, so we store
        // the result in InputResult for the caller to read after
        // ShowPopupAsync() returns.
        InputResult = inputs;
        
        // Close the popup
        await CloseAsync();
    }

    // ── Helper: ParseOrDefault ───────────────────────────────────
    // If the text is empty or not a valid number → return defaultValue.
    // Otherwise → return the parsed number.
    private double ParseOrDefault(string text, double defaultValue)
    {
        if (string.IsNullOrWhiteSpace(text))
            return defaultValue;

        return double.TryParse(text, out double parsed) ? parsed : defaultValue;
    }
}


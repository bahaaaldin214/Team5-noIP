using CommunityToolkit.Maui.Views;           // Popup base class
using EvergineViewport.MAUI.Models;          // DEAInputModel

namespace EvergineViewport.MAUI.Views;

public partial class VarInputPopup : Popup 
{
	public VarInputPopup()
	{
		InitializeComponent();

		GaitParamsPicker.SelectedIndex = 0;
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
	private void OnCancelClicked(object sender, EventArgs e)
	{
		Close(null);  // null = "user cancelled"
	}

	// ── Submit Button ────────────────────────────────────────────
	// 1. Validate the required Body Weight field.
	// 2. Read all other fields, falling back to defaults if blank.
	// 3. Pack everything into a DEAInputModel.
	// 4. Return it to the caller via Close().
	private void OnSubmitClicked(object sender, EventArgs e)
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
		// This means a user who never opens advanced settings gets the
		// same result as one who opened it and left everything blank.
		var inputs = new DEAInputModel
		{
			BodyWeight = bodyWeight,

			APSpring   = ParseOrDefault(APSpringEntry.Text,   defaultValue: 5000.0),
			MLSpring   = ParseOrDefault(MLSpringEntry.Text,   defaultValue: 5000.0),
			Tolerance  = ParseOrDefault(ToleranceEntry.Text,  defaultValue: 1e-6),
			Iterations = (int)ParseOrDefault(IterationsEntry.Text, defaultValue: 100),

			// SelectedItem is an object, so we cast to string.
			// The ?? operator means "if null, use Bergmann instead."
			GaitParams = GaitParamsPicker.SelectedItem?.ToString() ?? "Bergmann"
		};

		// ── Step 3: Return the filled-in model to the caller ─────
		// Whoever called ShowPopupAsync() will receive this object.
		Close(inputs);
	}

	// ── Helper: ParseOrDefault ───────────────────────────────────
	// If the text is empty or not a valid number → return defaultValue.
	// Otherwise → return the parsed number.
	//
	// Example:
	//   ParseOrDefault("",       5000.0) → 5000.0  (blank → default)
	//   ParseOrDefault("3000",   5000.0) → 3000.0  (valid → use it)
	//   ParseOrDefault("hello",  5000.0) → 5000.0  (invalid → default)
	//
	private double ParseOrDefault(string text, double defaultValue)
	{
		if (string.IsNullOrWhiteSpace(text))
			return defaultValue;

		return double.TryParse(text, out double parsed) ? parsed : defaultValue;
	}
}

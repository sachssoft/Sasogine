namespace Sachssoft.Engine.Controls;

public partial class ToggleButton
{
    /// <summary>
    /// Gets or sets whether the button is checked.
    /// </summary>
    /// <remarks>
    /// Setting this property updates the checked state and raises
    /// <see cref="CheckedChanged"/> when the state changes.
    /// An internal mixed state is exposed as <see langword="false"/>.
    /// </remarks>
    public bool IsChecked
    {
        get => ConfigIsChecked == true;
        set => SetChecked(value);
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ToggleButton";

    /// <summary>
    /// Gets the visual state identifier combining the selection
    /// state with the current interaction state.
    /// </summary>
    /// <remarks>
    /// Selection states are Checked, Unchecked, and Mixed.
    /// Interaction states are Normal, Hover, Pressed, and Disabled.
    /// </remarks>
    protected string SelectionState =>
        (ConfigIsChecked is null ? "Mixed" : IsChecked ? "Checked" : "Unchecked") + "." +
        (!IsAvailable() ? "Disabled" : IsHeld ? "Pressed" : IsPointerOver ? "Hover" : "Normal");

    /// <summary>Gets or locally assigns the nullable checked state and reports effective changes.</summary>
    internal bool? ConfigIsChecked
    {
        get => _styleIsChecked.Value;
        set
        {
            if (_styleIsChecked.SetLocal(value))
                NotifyPropertyChanged(IsCheckedChangedArgs);
        }
    }
}

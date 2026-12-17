namespace Sachssoft.Engine.Controls;

public abstract partial class ToggleButtonBase
{
    /// <summary>
    /// Gets or sets whether the button is checked.
    /// </summary>
    /// <remarks>
    /// Setting this property updates the checked state and raises
    /// <see cref="CheckedChanged"/> when the state changes.
    /// A null value represents an indeterminate state.
    /// </remarks>
    [StyleProperty(Category = "Interaction")]
    public bool? IsChecked
    {
        get => ConfigIsChecked;
        set => SetChecked(value);
    }

    /// <summary>
    /// Gets the visual state identifier combining the selection
    /// state with the current interaction state.
    /// </summary>
    /// <remarks>
    /// Selection states are Checked, Unchecked, and Mixed.
    /// Interaction states are Normal, Hover, Pressed, and Disabled.
    /// </remarks>
    protected string SelectionState =>
        (ConfigIsChecked is null ? "Mixed" : IsChecked == true ? "Checked" : "Unchecked") + "." +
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

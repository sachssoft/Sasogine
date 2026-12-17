using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;

namespace Sachssoft.Engine.Controls;

public partial class ValueTextBox
{
    /// <summary>
    /// Gets or sets the standard or custom numeric display format. Formatting does not change the stored value.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string NumberFormat
    {
        get => _styleNumberFormat.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != NumberFormat)
                _ = 0f.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            if (_styleNumberFormat.SetLocal(value))
                NotifyPropertyChanged(NumberFormatArgs);
        }
    }

    /// <summary>
    /// Gets or sets the numeric display culture. Editing also accepts dot and comma decimal separators; grouping is not accepted.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string CultureName
    {
        get => _styleCultureName.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != CultureName)
                _ = System.Globalization.CultureInfo.GetCultureInfo(value);
            if (_styleCultureName.SetLocal(value))
                NotifyPropertyChanged(CultureNameArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ValueTextBox";

    /// <summary>
    /// Gets the center editor, visible only while entering a number.
    /// </summary>
    public TextBox Editor => _editor;

    /// <summary>
    /// Gets the center range bar, visible outside text editing.
    /// </summary>
    public ValueBar RangeBar => _bar;

    /// <summary>
    /// Gets the repeating decrement button.
    /// </summary>
    public RepeatButton DecreaseButton => _decrease;

    /// <summary>
    /// Gets the repeating increment button.
    /// </summary>
    public RepeatButton IncreaseButton => _increase;

    /// <summary>
    /// Gets whether the center currently accepts text input.
    /// </summary>
    public bool IsEditing => _isEditing;

    /// <summary>
    /// Gets the arrow width in logical pixels, or assigns a local style override.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ButtonWidth
    {
        get => _buttonWidth.Value;
        set
        {
            if (_buttonWidth.SetLocal(value))
                NotifyPropertyChanged(ButtonWidthArgs);
        }
    }

    /// <summary>
    /// Gets the effective Minimum value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Minimum
    {
        get => _Minimum.Value;
        set
        {
            if (_Minimum.SetLocal(value))
                NotifyPropertyChanged(MinimumArgs);
        }
    }

    /// <summary>
    /// Gets the effective Maximum value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Maximum
    {
        get => _Maximum.Value;
        set
        {
            if (_Maximum.SetLocal(value))
                NotifyPropertyChanged(MaximumArgs);
        }
    }

    /// <summary>
    /// Gets the effective Step value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float Step
    {
        get => _Step.Value;
        set
        {
            if (_Step.SetLocal(value))
                NotifyPropertyChanged(StepArgs);
        }
    }

    /// <summary>
    /// Gets the clamped, step-aligned value or assigns a local override without replacing an active text draft.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Value
    {
        get => _Value.Value;
        set
        {
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (!float.IsFinite(Minimum) || !float.IsFinite(Maximum) || Maximum < Minimum)
                throw new InvalidOperationException("Invalid value range.");
            bool changed = _Value.SetLocal(Math.Clamp(value, Minimum, Maximum));
            if (changed)
                NotifyPropertyChanged(ValueArgs);
            if (!_syncing)
                Sync(changed);
        }
    }
}

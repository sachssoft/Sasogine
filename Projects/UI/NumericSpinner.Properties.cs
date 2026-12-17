using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

public partial class NumericSpinner
{
    /// <summary>
    /// Gets or sets the lower decimal bound; defaults to zero.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal Minimum
    {
        get => ConfigMinimum;
        set => ConfigMinimum = value;
    }

    /// <summary>
    /// Gets or sets the upper decimal bound; defaults to 100.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal Maximum
    {
        get => ConfigMaximum;
        set => ConfigMaximum = value;
    }

    /// <summary>
    /// Gets or sets the positive decimal increment; defaults to 1.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal Increment
    {
        get => ConfigIncrement;
        set => ConfigIncrement = value;
    }

    /// <summary>
    /// Gets the rounded, clamped decimal value or assigns a locally overridden value.
    /// </summary>
    /// <exception cref="InvalidOperationException">The configured range, increment or precision is invalid.</exception>
    [StyleProperty(Category = "Behavior")]
    public decimal Value
    {
        get => NormalizeValue(ConfigValue);
        set => SetValue(value);
    }

    /// <summary>
    /// Gets the text editor.
    /// </summary>
    public TextBox Editor => _editor;

    /// <summary>
    /// Gets the increment repeat button.
    /// </summary>
    public RepeatButton IncreaseButton => _increase;

    /// <summary>
    /// Gets the decrement repeat button.
    /// </summary>
    public RepeatButton DecreaseButton => _decrease;

    /// <summary>
    /// Gets or sets the standard or custom numeric display format. Formatting does not change the stored value. An empty format uses DecimalPlaces.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string NumberFormat
    {
        get => _styleNumberFormat.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != NumberFormat)
                _ = 0m.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            if (_styleNumberFormat.SetLocal(value))
                NotifyPropertyChanged(NumberFormatArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "NumericSpinner";

    /// <summary>Gets the requested numeric culture, or the invariant culture when no name is supplied.</summary>
    private CultureInfo Culture => ConfigCultureName.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(ConfigCultureName);

    /// <summary>Gets or sets the is read only stored in the style property.</summary>
    internal bool ConfigIsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets IsReadOnly; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsReadOnly
    {
        get => ConfigIsReadOnly;
        set => ConfigIsReadOnly = value;
    }

    /// <summary>Gets or sets the repeat delay stored in the style property.</summary>
    internal float ConfigRepeatDelay
    {
        get => _styleRepeatDelay.Value;
        set
        {
            if (_styleRepeatDelay.SetLocal(value))
                NotifyPropertyChanged(RepeatDelayChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets RepeatDelay; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Interaction", Min = 0, Step = 0.05, Unit = "s")]
    public float RepeatDelay
    {
        get => ConfigRepeatDelay;
        set => ConfigRepeatDelay = value;
    }

    /// <summary>Gets or sets the repeat interval stored in the style property.</summary>
    internal float ConfigRepeatInterval
    {
        get => _styleRepeatInterval.Value;
        set
        {
            if (_styleRepeatInterval.SetLocal(value))
                NotifyPropertyChanged(RepeatIntervalChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets RepeatInterval; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Interaction", Step = 0.01, Unit = "s")]
    public float RepeatInterval
    {
        get => ConfigRepeatInterval;
        set => ConfigRepeatInterval = value;
    }

    /// <summary>Gets or sets the numeric minimum stored in the style property.</summary>
    internal decimal ConfigMinimum
    {
        get => _styleMinimum.Value;
        set
        {
            if (_styleMinimum.SetLocal(value))
                NotifyPropertyChanged(MinimumChangedArgs);
        }
    }

    /// <summary>Gets or sets the numeric maximum stored in the style property.</summary>
    internal decimal ConfigMaximum
    {
        get => _styleMaximum.Value;
        set
        {
            if (_styleMaximum.SetLocal(value))
                NotifyPropertyChanged(MaximumChangedArgs);
        }
    }

    /// <summary>Gets or sets the numeric value stored in the style property.</summary>
    internal decimal ConfigValue
    {
        get => _styleValue.Value;
        set
        {
            if (_styleValue.SetLocal(value))
                NotifyPropertyChanged(ValueChangedArgs);
        }
    }

    /// <summary>Gets or sets the numeric increment stored in the style property.</summary>
    internal decimal ConfigIncrement
    {
        get => _styleIncrement.Value;
        set
        {
            if (_styleIncrement.SetLocal(value))
                NotifyPropertyChanged(IncrementChangedArgs);
        }
    }

    /// <summary>Gets or sets the decimal places stored in the style property.</summary>
    internal int ConfigDecimalPlaces
    {
        get => _styleDecimalPlaces.Value;
        set
        {
            if (_styleDecimalPlaces.SetLocal(value))
                NotifyPropertyChanged(DecimalPlacesChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the stored decimal precision from 0 to 28. Zero rounds values to integers; NumberFormat only changes their display.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0, Max = 28, Step = 1)]
    public int DecimalPlaces
    {
        get => ConfigDecimalPlaces;
        set => ConfigDecimalPlaces = value;
    }

    /// <summary>Gets or sets the culture name stored in the style property.</summary>
    internal string ConfigCultureName
    {
        get => _styleCultureName.Value;
        set
        {
            if (_styleCultureName.SetLocal(value))
                NotifyPropertyChanged(CultureNameChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets CultureName; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string CultureName
    {
        get => ConfigCultureName;
        set => ConfigCultureName = value;
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

public partial class NumericSpinner
{
    /// <summary>
    /// Gets or sets minimum value.
    /// </summary>
    public decimal Minimum
    {
        get => ConfigNumericMinimum;
        set => ConfigNumericMinimum = value;
    }

    /// <summary>
    /// Gets or sets maximum value.
    /// </summary>
    public decimal Maximum
    {
        get => ConfigNumericMaximum;
        set => ConfigNumericMaximum = value;
    }

    /// <summary>
    /// Gets or sets the increment.
    /// </summary>
    public decimal Increment
    {
        get => ConfigNumericIncrement;
        set => ConfigNumericIncrement = value;
    }

    /// <summary>
    /// Gets or sets the rounded, clamped decimal value.
    /// </summary>
    public decimal Value
    {
        get
        {
            return ConfigNumericValue;
        }

        set
        {
            Validate();
            SetValue(value);
        }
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
    internal decimal ConfigNumericMinimum
    {
        get => _styleNumericMinimum.Value;
        set
        {
            if (_styleNumericMinimum.SetLocal(value))
                NotifyPropertyChanged(NumericMinimumChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets NumericMinimum; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal NumericMinimum
    {
        get => ConfigNumericMinimum;
        set => ConfigNumericMinimum = value;
    }

    /// <summary>Gets or sets the numeric maximum stored in the style property.</summary>
    internal decimal ConfigNumericMaximum
    {
        get => _styleNumericMaximum.Value;
        set
        {
            if (_styleNumericMaximum.SetLocal(value))
                NotifyPropertyChanged(NumericMaximumChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets NumericMaximum; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal NumericMaximum
    {
        get => ConfigNumericMaximum;
        set => ConfigNumericMaximum = value;
    }

    /// <summary>Gets or sets the numeric value stored in the style property.</summary>
    internal decimal ConfigNumericValue
    {
        get => _styleNumericValue.Value;
        set
        {
            if (_styleNumericValue.SetLocal(value))
                NotifyPropertyChanged(NumericValueChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets NumericValue; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal NumericValue
    {
        get => ConfigNumericValue;
        set => ConfigNumericValue = value;
    }

    /// <summary>Gets or sets the numeric increment stored in the style property.</summary>
    internal decimal ConfigNumericIncrement
    {
        get => _styleNumericIncrement.Value;
        set
        {
            if (_styleNumericIncrement.SetLocal(value))
                NotifyPropertyChanged(NumericIncrementChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets NumericIncrement; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public decimal NumericIncrement
    {
        get => ConfigNumericIncrement;
        set => ConfigNumericIncrement = value;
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

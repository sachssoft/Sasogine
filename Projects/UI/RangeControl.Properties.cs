using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

public abstract partial class RangeControl
{
    /// <summary>
    /// Gets the clamped current value or sets a finite value, clamped to the range and snapped to the configured step when positive.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is not finite.</exception>
    /// <exception cref="InvalidOperationException">The configured range is invalid.</exception>
    [StyleProperty(Category = "Behavior")]
    public float Value
    {
        get
        {
            ValidateRange();
            return Math.Clamp(ConfigValue, Minimum, Maximum);
        }

        set
        {
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            ValidateRange();
            ConfigValue = NormalizeValue(value);
            Notify();
        }
    }

    /// <summary>
    /// Gets the normalized position of the current value in the range, or zero when the bounds are equal.
    /// </summary>
    protected float Fraction => Maximum == Minimum ? 0 : (float)(((double)Value - Minimum) / ((double)Maximum - Minimum));

    /// <summary>Gets or sets the value stored in the style property.</summary>
    internal float ConfigValue
    {
        get => _styleValue.Value;
        set
        {
            if (_styleValue.SetLocal(value))
                NotifyPropertyChanged(ValueChangedArgs);
        }
    }
}

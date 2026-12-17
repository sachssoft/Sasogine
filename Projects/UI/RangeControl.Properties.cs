using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

public abstract partial class RangeControl
{
    /// <summary>
    /// Gets or sets the finite lower bound of the range; defaults to zero.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Minimum
    {
        get => ConfigMinimum;
        set => ConfigMinimum = value;
    }

    /// <summary>
    /// Gets or sets the finite upper bound of the range, not smaller than the minimum; defaults to 100.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Maximum
    {
        get => ConfigMaximum;
        set => ConfigMaximum = value;
    }

    /// <summary>
    /// Gets or sets the nonnegative increment used for small keyboard or pointer adjustments; defaults to 1.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float SmallChange
    {
        get => ConfigSmallChange;
        set => ConfigSmallChange = value;
    }

    /// <summary>
    /// Gets or sets the nonnegative increment used for page adjustments; defaults to 10.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float LargeChange
    {
        get => ConfigLargeChange;
        set => ConfigLargeChange = value;
    }

    /// <summary>
    /// Gets or sets the horizontal or vertical direction of the control; defaults to horizontal.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => ConfigOrientation;
        set => ConfigOrientation = value;
    }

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
            float next = Math.Clamp(value, Minimum, Maximum), step = ConfigStep;
            if (step > 0)
                next = (float)Math.Clamp(Minimum + Math.Round(((double)next - Minimum) / step, MidpointRounding.AwayFromZero) * step, Minimum, Maximum);
            ConfigValue = next;
            Notify();
        }
    }

    /// <summary>
    /// Gets the normalized position of the current value in the range, or zero when the bounds are equal.
    /// </summary>
    protected float Fraction => Maximum == Minimum ? 0 : (float)(((double)Value - Minimum) / ((double)Maximum - Minimum));

    /// <summary>Gets or sets the orientation stored in the style property.</summary>
    internal Orientation ConfigOrientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the minimum stored in the style property.</summary>
    internal float ConfigMinimum
    {
        get => _styleMinimum.Value;
        set
        {
            if (_styleMinimum.SetLocal(value))
                NotifyPropertyChanged(MinimumChangedArgs);
        }
    }

    /// <summary>Gets or sets the maximum stored in the style property.</summary>
    internal float ConfigMaximum
    {
        get => _styleMaximum.Value;
        set
        {
            if (_styleMaximum.SetLocal(value))
                NotifyPropertyChanged(MaximumChangedArgs);
        }
    }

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

    /// <summary>Gets or sets the small change stored in the style property.</summary>
    internal float ConfigSmallChange
    {
        get => _styleSmallChange.Value;
        set
        {
            if (_styleSmallChange.SetLocal(value))
                NotifyPropertyChanged(SmallChangeChangedArgs);
        }
    }

    /// <summary>Gets or sets the large change stored in the style property.</summary>
    internal float ConfigLargeChange
    {
        get => _styleLargeChange.Value;
        set
        {
            if (_styleLargeChange.SetLocal(value))
                NotifyPropertyChanged(LargeChangeChangedArgs);
        }
    }

    /// <summary>Gets or sets the step stored in the style property.</summary>
    internal float ConfigStep
    {
        get => _styleStep.Value;
        set
        {
            if (_styleStep.SetLocal(value))
                NotifyPropertyChanged(StepChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative quantization step; zero disables snapping.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float Step
    {
        get => ConfigStep;
        set => ConfigStep = value;
    }
}

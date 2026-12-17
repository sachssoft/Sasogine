using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

public abstract partial class RangeControlBase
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

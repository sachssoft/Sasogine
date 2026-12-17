using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Common finite bounds, increments and quantization for scalar and interval controls.
/// </summary>
public abstract partial class RangeControlBase : Control
{
    /// <summary>Identifies changes to LargeChange.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LargeChangeChangedArgs = new(nameof(LargeChange));

    /// <summary>Identifies changes to Maximum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumChangedArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to Minimum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumChangedArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to SmallChange.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SmallChangeChangedArgs = new(nameof(SmallChange));

    /// <summary>Identifies changes to Step.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StepChangedArgs = new(nameof(Step));

    /// <summary>Stores the styled or locally assigned large change.</summary>
    private StyleProperty<float> _styleLargeChange = new(10f);

    /// <summary>Stores the styled or locally assigned maximum.</summary>
    private StyleProperty<float> _styleMaximum = new(100f);

    /// <summary>Stores the styled or locally assigned minimum.</summary>
    private StyleProperty<float> _styleMinimum = new(0f);

    /// <summary>Stores the styled or locally assigned small change.</summary>
    private StyleProperty<float> _styleSmallChange = new(1f);

    /// <summary>Stores the styled or locally assigned step.</summary>
    private StyleProperty<float> _styleStep = new(0f);

    /// <summary>
    /// Initializes common range configuration.
    /// </summary>
    protected RangeControlBase() : base()
    {
    }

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

    /// <summary>
    /// Validates the finite range, nonnegative increments and step.
    /// </summary>
    /// <exception cref="InvalidOperationException">The configured range, increments or step is invalid.</exception>
    protected virtual void ValidateRange()
    {
        float step = ConfigStep;
        if (!float.IsFinite(Minimum) || !float.IsFinite(Maximum) || Maximum < Minimum || !float.IsFinite(SmallChange) || SmallChange < 0 || !float.IsFinite(LargeChange) || LargeChange < 0 || !float.IsFinite(step) || step < 0)
            throw new InvalidOperationException("Invalid control range.");
    }

    /// <summary>Clamps and quantizes a finite value using the configured bounds and step.</summary>
    /// <param name="value">The value to normalize.</param>
    /// <returns>The clamped and optionally snapped value.</returns>
    protected float NormalizeValue(float value) => NormalizeValue(value, Minimum, Maximum, ConfigStep);

    /// <summary>Clamps and quantizes a finite value using explicitly supplied range settings.</summary>
    /// <param name="value">The value to normalize.</param>
    /// <param name="minimum">The validated lower bound.</param>
    /// <param name="maximum">The validated upper bound.</param>
    /// <param name="step">The validated nonnegative quantization step.</param>
    /// <returns>The clamped and optionally snapped value.</returns>
    internal static float NormalizeValue(float value, float minimum, float maximum, float step)
    {
        float next = Math.Clamp(value, minimum, maximum);
        if (step <= 0 || next == minimum || next == maximum)
            return next;

        double snapped = Math.Clamp(minimum + Math.Round(((double)next - minimum) / step, MidpointRounding.AwayFromZero) * step, minimum, maximum);
        return (float)(maximum - (double)next < Math.Abs(snapped - next) ? maximum : snapped);
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The explicit style values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(Minimum):
                    if (_styleMinimum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinimumChangedArgs);
                    break;
                case nameof(Maximum):
                    if (_styleMaximum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MaximumChangedArgs);
                    break;
                case nameof(SmallChange):
                    if (_styleSmallChange.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(SmallChangeChangedArgs);
                    break;
                case nameof(LargeChange):
                    if (_styleLargeChange.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(LargeChangeChangedArgs);
                    break;
                case nameof(Step):
                    if (_styleStep.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(StepChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(Minimum) => _styleMinimum.HasLocalValue,
        nameof(Maximum) => _styleMaximum.HasLocalValue,
        nameof(SmallChange) => _styleSmallChange.HasLocalValue,
        nameof(LargeChange) => _styleLargeChange.HasLocalValue,
        nameof(Step) => _styleStep.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <summary>Removes a local range setting and restores the current style value.</summary>
    /// <param name="property">The style property whose override is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(Minimum):
                if (_styleMinimum.ClearLocal())
                    NotifyPropertyChanged(MinimumChangedArgs);
                return;
            case nameof(Maximum):
                if (_styleMaximum.ClearLocal())
                    NotifyPropertyChanged(MaximumChangedArgs);
                return;
            case nameof(SmallChange):
                if (_styleSmallChange.ClearLocal())
                    NotifyPropertyChanged(SmallChangeChangedArgs);
                return;
            case nameof(LargeChange):
                if (_styleLargeChange.ClearLocal())
                    NotifyPropertyChanged(LargeChangeChangedArgs);
                return;
            case nameof(Step):
                if (_styleStep.ClearLocal())
                    NotifyPropertyChanged(StepChangedArgs);
                return;
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        if (_styleMinimum.BeginStyle(0f))
            NotifyPropertyChanged(MinimumChangedArgs);
        if (_styleMaximum.BeginStyle(100f))
            NotifyPropertyChanged(MaximumChangedArgs);
        if (_styleSmallChange.BeginStyle(1f))
            NotifyPropertyChanged(SmallChangeChangedArgs);
        if (_styleLargeChange.BeginStyle(10f))
            NotifyPropertyChanged(LargeChangeChangedArgs);
        if (_styleStep.BeginStyle(0f))
            NotifyPropertyChanged(StepChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleMinimum.CommitStyle())
            NotifyPropertyChanged(MinimumChangedArgs);
        if (_styleMaximum.CommitStyle())
            NotifyPropertyChanged(MaximumChangedArgs);
        if (_styleSmallChange.CommitStyle())
            NotifyPropertyChanged(SmallChangeChangedArgs);
        if (_styleLargeChange.CommitStyle())
            NotifyPropertyChanged(LargeChangeChangedArgs);
        if (_styleStep.CommitStyle())
            NotifyPropertyChanged(StepChangedArgs);
    }
}

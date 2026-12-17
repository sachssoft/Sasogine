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
    protected float NormalizeValue(float value)
    {
        float next = Math.Clamp(value, Minimum, Maximum), step = ConfigStep;
        return step > 0 ? (float)Math.Clamp(Minimum + Math.Round(((double)next - Minimum) / step, MidpointRounding.AwayFromZero) * step, Minimum, Maximum) : next;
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

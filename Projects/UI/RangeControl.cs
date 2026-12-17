using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Common finite range configuration and clamped, live value state.
/// </summary>
public abstract partial class RangeControl : Control
{
    /// <summary>Identifies changes to LargeChange.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LargeChangeChangedArgs = new(nameof(LargeChange));

    /// <summary>Identifies changes to Maximum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumChangedArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to Minimum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumChangedArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to Orientation.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs OrientationChangedArgs = new(nameof(Orientation));

    /// <summary>Identifies changes to SmallChange.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SmallChangeChangedArgs = new(nameof(SmallChange));

    /// <summary>Identifies changes to Step.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StepChangedArgs = new(nameof(Step));

    /// <summary>Identifies changes to Value.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ValueChangedArgs = new(nameof(Value));

    /// <summary>Stores the styled or locally assigned orientation.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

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

    /// <summary>Stores the styled or locally assigned value.</summary>
    private StyleProperty<float> _styleValue = new(0f);

    /// <summary>Stores the most recent effective value reported to listeners.</summary>
    private float _notifiedValue;

    /// <summary>
    /// Occurs when the effective clamped value changes.
    /// </summary>
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Initializes a new range control instance.
    /// </summary>
    protected RangeControl() : base()
    {
    }

    /// <summary>
    /// Validates the finite range, nonnegative increments, step and supported orientation.
    /// </summary>
    /// <exception cref="InvalidOperationException">The configured range, value, increments, step or orientation is invalid.</exception>
    protected void ValidateRange()
    {
        float step = ConfigStep;
        if (!float.IsFinite(Minimum) || !float.IsFinite(Maximum) || Maximum < Minimum || !float.IsFinite(ConfigValue) || !float.IsFinite(SmallChange) || SmallChange < 0 || !float.IsFinite(LargeChange) || LargeChange < 0 || !float.IsFinite(step) || step < 0 || Orientation is not (Orientation.Horizontal or Orientation.Vertical))
            throw new InvalidOperationException("Invalid control range.");
    }

    /// <summary>Raises a value change notification only when the effective value differs from the last notification.</summary>
    private void Notify()
    {
        float value = Value;
        if (value == _notifiedValue)
            return;
        _notifiedValue = value;
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        Notify();
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type == ControlInputEventType.KeyDown)
        {
            switch (input.Key)
            {
                case Keys.Left:
                case Keys.Down:
                    Value = Value - SmallChange;
                    break;
                case Keys.Right:
                case Keys.Up:
                    Value = Value + SmallChange;
                    break;
                case Keys.PageDown:
                    Value = Value - LargeChange;
                    break;
                case Keys.PageUp:
                    Value = Value + LargeChange;
                    break;
                case Keys.Home:
                    Value = Minimum;
                    break;
                case Keys.End:
                    Value = Maximum;
                    break;
                default:
                    return;
            }

            args.Handled = true;
        }
    }

    /// <summary>
    /// Sets the value represented by a normalized position in the range.
    /// </summary>
    /// <param name="fraction">The normalized position; values outside zero to one are clamped.</param>
    protected void SetFraction(double fraction) => Value = (float)(Minimum + Math.Clamp(fraction, 0, 1) * ((double)Maximum - Minimum));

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
                case nameof(Orientation):
                    if (_styleOrientation.Apply(Converters.Convert<Orientation>("Orientation", entry.Value)))
                        NotifyPropertyChanged(OrientationChangedArgs);
                    break;
                case nameof(Minimum):
                    if (_styleMinimum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinimumChangedArgs);
                    break;
                case nameof(Maximum):
                    if (_styleMaximum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MaximumChangedArgs);
                    break;
                case nameof(Value):
                    if (_styleValue.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ValueChangedArgs);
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
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(Orientation):
                return _styleOrientation.HasLocalValue;
            case nameof(Minimum):
                return _styleMinimum.HasLocalValue;
            case nameof(Maximum):
                return _styleMaximum.HasLocalValue;
            case nameof(Value):
                return _styleValue.HasLocalValue;
            case nameof(SmallChange):
                return _styleSmallChange.HasLocalValue;
            case nameof(LargeChange):
                return _styleLargeChange.HasLocalValue;
            case nameof(Step):
                return _styleStep.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The style property whose local assignment is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(Orientation):
                if (_styleOrientation.ClearLocal())
                    NotifyPropertyChanged(OrientationChangedArgs);
                return;
            case nameof(Minimum):
                if (_styleMinimum.ClearLocal())
                    NotifyPropertyChanged(MinimumChangedArgs);
                return;
            case nameof(Maximum):
                if (_styleMaximum.ClearLocal())
                    NotifyPropertyChanged(MaximumChangedArgs);
                return;
            case nameof(Value):
                if (_styleValue.ClearLocal())
                    NotifyPropertyChanged(ValueChangedArgs);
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
        if (_styleOrientation.BeginStyle(Orientation.Horizontal))
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleMinimum.BeginStyle(0f))
            NotifyPropertyChanged(MinimumChangedArgs);
        if (_styleMaximum.BeginStyle(100f))
            NotifyPropertyChanged(MaximumChangedArgs);
        if (_styleValue.BeginStyle(0f))
            NotifyPropertyChanged(ValueChangedArgs);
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
        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleMinimum.CommitStyle())
            NotifyPropertyChanged(MinimumChangedArgs);
        if (_styleMaximum.CommitStyle())
            NotifyPropertyChanged(MaximumChangedArgs);
        if (_styleValue.CommitStyle())
            NotifyPropertyChanged(ValueChangedArgs);
        if (_styleSmallChange.CommitStyle())
            NotifyPropertyChanged(SmallChangeChangedArgs);
        if (_styleLargeChange.CommitStyle())
            NotifyPropertyChanged(LargeChangeChangedArgs);
        if (_styleStep.CommitStyle())
            NotifyPropertyChanged(StepChangedArgs);
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A finite range control with a single clamped live value.
/// </summary>
public abstract partial class RangeControl : RangeControlBase
{
    /// <summary>Identifies changes to Value.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ValueChangedArgs = new(nameof(Value));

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
    /// Validates the finite range, nonnegative increments and step.
    /// </summary>
    /// <exception cref="InvalidOperationException">The configured range, value, increments or step is invalid.</exception>
    protected override void ValidateRange()
    {
        base.ValidateRange();
        if (!float.IsFinite(ConfigValue))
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
                case nameof(Value):
                    if (_styleValue.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ValueChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(Value):
                return _styleValue.HasLocalValue;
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
            case nameof(Value):
                if (_styleValue.ClearLocal())
                    NotifyPropertyChanged(ValueChangedArgs);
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
        if (_styleValue.BeginStyle(0f))
            NotifyPropertyChanged(ValueChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleValue.CommitStyle())
            NotifyPropertyChanged(ValueChangedArgs);
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Globalization;
using System.ComponentModel;
using System.Windows.Input;

namespace Sachssoft.Engine.Controls;

public sealed partial class RotationControl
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
    /// Gets or sets the numeric culture name. An empty name selects the invariant culture.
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
    protected override string DefaultStyleName => "RotationControl";

    /// <summary>
    /// Gets or sets the clockwise angle in degrees, normalized to [0, 360).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned angle is not finite.</exception>
    [StyleProperty(Category = "Interaction", Unit = "°")]
    public float AngleDegrees
    {
        get => ConfigAngleDegrees;
        set
        {
            float next = NormalizeAngle(value), before = AngleDegrees;
            if (!_observed.WasEnsured)
                _observed.Set(before);
            ConfigAngleDegrees = next;
            Notify();
        }
    }

    /// <summary>
    /// Gets or sets the positive angle step used by arrow keys and the mouse wheel.
    /// </summary>
    /// <remarks>The default is one degree. Valid values are finite and in (0, 360].</remarks>
    [StyleProperty(Category = "Interaction", Unit = "°")]
    public float AngleIncrement { get => ConfigAngleIncrement; set => ConfigAngleIncrement = value; }

    /// <summary>
    /// Gets or sets the angle interval used for Shift snapping and page-key adjustments.
    /// </summary>
    /// <remarks>The default is 15 degrees. Valid values are finite and in (0, 360].</remarks>
    [StyleProperty(Category = "Interaction", Unit = "°")]
    public float AngleSnap { get => ConfigAngleSnap; set => ConfigAngleSnap = value; }

    /// <summary>
    /// Gets or sets whether user input is prevented from changing the angle.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsReadOnly { get => ConfigIsReadOnly; set => ConfigIsReadOnly = value; }

    /// <summary>
    /// Gets or sets the command executed after a completed angle change.
    /// </summary>
    /// <remarks>When <see cref="CommandParameter"/> is null, the current angle is passed as the command parameter.</remarks>
    [StyleProperty(Category = "Interaction")]
    public ICommand? Command { get => ConfigCommand; set => ConfigCommand = value; }

    /// <summary>
    /// Gets or sets the parameter passed to the completion command.
    /// </summary>
    /// <remarks>A null value uses <see cref="AngleDegrees"/> instead.</remarks>
    [StyleProperty(Category = "Interaction")]
    public  object? CommandParameter
    {
        get => ConfigCommandParameter;
        set => ConfigCommandParameter = value;
    }

    /// <summary>
    /// Gets whether a pointer drag is currently active.
    /// </summary>
    public bool IsEditing => _pointer is not null;

    /// <summary>
    /// Gets the center of the dial in root logical coordinates.
    /// </summary>
    public Vector2 DialCenter => _center;

    /// <summary>
    /// Gets the dial radius in logical units.
    /// </summary>
    public float DialRadius => _radius;

    private object Parameter => CommandParameter ?? AngleDegrees;

    private bool CanEdit => !IsReadOnly && (Command?.CanExecute(Parameter) ?? true);

    internal bool ConfigIsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    internal ICommand? ConfigCommand
    {
        get => _styleCommand.Value;
        set
        {
            if (_styleCommand.SetLocal(value))
                NotifyPropertyChanged(CommandChangedArgs);
        }
    }

    internal object? ConfigCommandParameter
    {
        get => _styleCommandParameter.Value;
        set
        {
            if (_styleCommandParameter.SetLocal(value))
                NotifyPropertyChanged(CommandParameterChangedArgs);
        }
    }

    internal float ConfigAngleDegrees
    {
        get => _styleAngleDegrees.Value;
        set
        {
            if (_styleAngleDegrees.SetLocal(value))
                NotifyPropertyChanged(AngleDegreesChangedArgs);
        }
    }

    internal float ConfigAngleIncrement
    {
        get => _styleAngleIncrement.Value;
        set
        {
            if (_styleAngleIncrement.SetLocal(value))
                NotifyPropertyChanged(AngleIncrementChangedArgs);
        }
    }

    internal float ConfigAngleSnap
    {
        get => _styleAngleSnap.Value;
        set
        {
            if (_styleAngleSnap.SetLocal(value))
                NotifyPropertyChanged(AngleSnapChangedArgs);
        }
    }
}

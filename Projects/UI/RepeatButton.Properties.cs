namespace Sachssoft.Engine.Controls;

public partial class RepeatButton
{
    /// <summary>
    /// Gets or sets the initial delay, in seconds, before repeated activation begins.
    /// </summary>
    /// <remarks>
    /// The default value is 0.4 seconds.
    /// The value must be finite and greater than or equal to zero.
    /// </remarks>
    [StyleProperty(Category = "Animation", Min = 0, Unit = "s")]
    public float RepeatDelay
    {
        get => ConfigRepeatDelay;
        set => ConfigRepeatDelay = value;
    }

    /// <summary>
    /// Gets or sets the interval, in seconds, between repeated activations.
    /// </summary>
    /// <remarks>
    /// The default value is 0.075 seconds.
    /// The value must be finite and at least 0.01 seconds.
    /// </remarks>
    [StyleProperty(Category = "Animation", Min = 0, Unit = "s")]
    public float RepeatInterval
    {
        get => ConfigRepeatInterval;
        set => ConfigRepeatInterval = value;
    }

    /// <inheritdoc/>
    public override bool IsHeld => _held && (_keyboard || _inside);

    /// <inheritdoc/>
    protected override string DefaultStyleName => "RepeatButton";

    /// <summary>Gets or locally assigns the initial repeat delay in seconds.</summary>
    internal float ConfigRepeatDelay
    {
        get => _styleRepeatDelay.Value;
        set
        {
            if (_styleRepeatDelay.SetLocal(value))
                NotifyPropertyChanged(RepeatDelayChangedArgs);
        }
    }

    /// <summary>Gets or locally assigns the interval in seconds between repeat activations.</summary>
    internal float ConfigRepeatInterval
    {
        get => _styleRepeatInterval.Value;
        set
        {
            if (_styleRepeatInterval.SetLocal(value))
                NotifyPropertyChanged(RepeatIntervalChangedArgs);
        }
    }
}

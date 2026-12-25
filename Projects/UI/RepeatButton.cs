
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Represents a button that activates immediately when pressed
/// and repeatedly while the activation input remains held.
/// </summary>
/// <remarks>
/// <para>
/// The first activation occurs immediately. Additional activations
/// begin after <see cref="RepeatDelay"/> and continue at intervals
/// defined by <see cref="RepeatInterval"/>.
/// </para>
/// <para>
/// Repetition uses the elapsed time supplied by the update loop.
/// No independent timers or background threads are created.
/// </para>
/// <para>
/// Each activation follows the standard <see cref="ButtonBase"/>
/// behavior, raising the Clicked event before executing the command.
/// </para>
/// </remarks>
public partial class RepeatButton : ButtonBase
{
    /// <summary>Limits catch-up activations after a stalled frame.</summary>
    private const int MaximumRepeatsPerFrame = 32;

    /// <summary>Identifies changes to RepeatDelay.</summary>
    private static readonly PropertyChangedEventArgs RepeatDelayChangedArgs = new(nameof(RepeatDelay));

    /// <summary>Identifies changes to RepeatInterval.</summary>
    private static readonly PropertyChangedEventArgs RepeatIntervalChangedArgs = new(nameof(RepeatInterval));

    /// <summary>Tracks the configured delay for beginning repeated activation.</summary>
    private ChangeTracker<float> _delay;

    /// <summary>Tracks the configured interval between repeat activations.</summary>
    private ChangeTracker<float> _interval;

    /// <summary>Stores the pointer that started the active repeat sequence.</summary>
    private ControlPointer _pointer;

    /// <summary>Stores the keyboard key that started the active repeat sequence.</summary>
    private Keys _key;

    /// <summary>Stores the styled or locally assigned delay before repeating.</summary>
    private StyleProperty<float> _styleRepeatDelay = new(0.4f);

    /// <summary>Stores the styled or locally assigned interval between repeated activations.</summary>
    private StyleProperty<float> _styleRepeatInterval = new(0.075f);

    /// <summary>Indicates that a repeat activation input is currently held.</summary>
    private bool _held;

    /// <summary>Indicates whether the captured pointer remains over the button.</summary>
    private bool _inside;

    /// <summary>Indicates that the active repeat sequence was started by a keyboard key.</summary>
    private bool _keyboard;

    /// <summary>Accumulates the elapsed time in the active repeat sequence.</summary>
    private double _elapsed;

    /// <summary>Stores the time at which the next repeat activation is due.</summary>
    private double _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="RepeatButton"/> class.
    /// </summary>
    public RepeatButton()
    {
    }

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
    /// The value must be finite and at least 0.01 seconds. Catch-up activations are limited per frame.
    /// </remarks>
    [StyleProperty(Category = "Animation", Min = 0.01, Unit = "s")]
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
            ValidateTiming(value, 0);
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
            ValidateTiming(value, 0.01f);
            if (_styleRepeatInterval.SetLocal(value))
                NotifyPropertyChanged(RepeatIntervalChangedArgs);
        }
    }

    /// <summary>Rejects invalid timing before committing a local or styled value.</summary>
    /// <param name="value">The requested delay or interval in seconds.</param>
    /// <param name="minimum">The smallest supported timing value.</param>
    private static void ValidateTiming(float value, float minimum)
    {
        if (!float.IsFinite(value) || value < minimum)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();

        _delay.EnsureChange(ConfigRepeatDelay);
        _interval.EnsureChange(ConfigRepeatInterval);

        if (!float.IsFinite(_delay.NewValue) || _delay.NewValue < 0 ||
            !float.IsFinite(_interval.NewValue) || _interval.NewValue < 0.01f)
        {
            throw new InvalidOperationException("Invalid repeat timing.");
        }
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        ControlInputEvent input = args.Input;

        if (input.Type == ControlInputEventType.PointerDown &&
            input.Button == MouseButton.Left && !_held && CanExecute)
        {
            _held = true;
            _inside = true;
            _keyboard = false;
            _pointer = input.Pointer;

            context.CapturePointer(this);
            IsJustPressed = true;
            Begin();

            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerMove &&
                 _held && !_keyboard && input.Pointer == _pointer)
        {
            _inside = context.Workspace.PointerHits(this, input.Position);
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerUp &&
                 input.Button == MouseButton.Left &&
                 _held && !_keyboard && input.Pointer == _pointer)
        {
            _held = false;
            context.ReleasePointer(this);
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.KeyDown &&
                 IsFocused && input.Key is Keys.Space or Keys.Enter)
        {
            if (!_held && !input.IsRepeat && CanExecute)
            {
                _held = true;
                _keyboard = true;
                _key = input.Key;
                IsJustPressed = true;

                Begin();
            }

            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.KeyUp &&
                 _held && _keyboard && input.Key == _key)
        {
            _held = false;
            args.Handled = true;
        }
    }

    /// <summary>
    /// Starts a new activation sequence and performs the initial click.
    /// </summary>
    private void Begin()
    {
        _elapsed = 0;
        _next = ConfigRepeatDelay;

        PerformClick();
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);

        if (!_held)
            return;
        if (!IsAvailable() || !CanExecute)
        {
            StopRepeating();
            return;
        }

        if (!_keyboard && !_inside)
            return;

        _elapsed += Math.Max(0, elapsed.TotalSeconds);

        for (int count = 0; count < MaximumRepeatsPerFrame && _held && _elapsed >= _next; count++)
        {
            _next += ConfigRepeatInterval;
            PerformClick();

            if (!IsAvailable() || !CanExecute)
                StopRepeating();
        }

        if (_held && _elapsed >= _next)
            _next = _elapsed + ConfigRepeatInterval;
    }

    /// <summary>Stops a repeat sequence and releases only its own pointer capture.</summary>
    private void StopRepeating()
    {
        bool pointerHeld = _held && !_keyboard;
        _held = false;
        _keyboard = false;
        _inside = false;
        if (pointerHeld)
            Workspace?.ReleasePointer(this, _pointer);
    }

    /// <inheritdoc/>
    protected override void OnFocusLost()
    {
        base.OnFocusLost();

        if (_keyboard)
            OnInteractionCancelled();
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        _held = false;
        _keyboard = false;
        _inside = false;

        base.OnInteractionCancelled();
    }

    /// <summary>
    /// Applies the control's explicit style values without replacing
    /// locally assigned property values.
    /// </summary>
    /// <param name="style">The style containing the values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);

        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(RepeatDelay):
                    float delay = Converters.Convert<float>("Single", entry.Value);
                    ValidateTiming(delay, 0);
                    if (_styleRepeatDelay.Apply(delay))
                        NotifyPropertyChanged(RepeatDelayChangedArgs);
                    break;

                case nameof(RepeatInterval):
                    float interval = Converters.Convert<float>("Single", entry.Value);
                    ValidateTiming(interval, 0.01f);
                    if (_styleRepeatInterval.Apply(interval))
                        NotifyPropertyChanged(RepeatIntervalChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        return property switch
        {
            nameof(RepeatDelay) => _styleRepeatDelay.HasLocalValue,
            nameof(RepeatInterval) => _styleRepeatInterval.HasLocalValue,
            _ => base.IsStyleLocal(property)
        };
    }

    /// <summary>
    /// Removes a local property override and restores its current style value.
    /// </summary>
    /// <param name="property">The name of the property to reset.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(RepeatDelay):
                if (_styleRepeatDelay.ClearLocal())
                    NotifyPropertyChanged(RepeatDelayChangedArgs);
                return;

            case nameof(RepeatInterval):
                if (_styleRepeatInterval.ClearLocal())
                    NotifyPropertyChanged(RepeatIntervalChangedArgs);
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

        if (_styleRepeatDelay.BeginStyle(0.4f))
            NotifyPropertyChanged(RepeatDelayChangedArgs);

        if (_styleRepeatInterval.BeginStyle(0.075f))
            NotifyPropertyChanged(RepeatIntervalChangedArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleRepeatDelay.CommitStyle())
            NotifyPropertyChanged(RepeatDelayChangedArgs);

        if (_styleRepeatInterval.CommitStyle())
            NotifyPropertyChanged(RepeatIntervalChangedArgs);
    }
}

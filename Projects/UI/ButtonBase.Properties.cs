namespace Sachssoft.Engine.Controls;

public abstract partial class ButtonBase
{
    /// <summary>
    /// Gets or sets the command executed after the <see cref="Clicked"/> event.
    /// </summary>
    /// <remarks>
    /// Supports standard <see cref="ICommand"/> implementations,
    /// including Sasogine Command and Command&lt;T&gt;.
    /// A command that cannot execute makes the button unavailable.
    /// </remarks>
    [StyleProperty(Category = "Interaction")]
    public ICommand? Command
    {
        get => ConfigCommand;
        set => ConfigCommand = value;
    }

    /// <summary>
    /// Gets or sets the parameter passed to the command's
    /// CanExecute and Execute methods.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public object? CommandParameter
    {
        get => ConfigCommandParameter;
        set => ConfigCommandParameter = value;
    }

    /// <summary>
    /// Gets whether the current command can execute with the current parameter.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="true"/> when no command is assigned.
    /// This property evaluates the command immediately.
    /// </remarks>
    public bool CanExecute => Command?.CanExecute(CommandParameter) ?? true;

    /// <summary>
    /// Gets or sets whether the button is enabled.
    /// </summary>
    /// <remarks>
    /// The effective enabled state combines the inherited enabled state
    /// with the availability of the current command.
    /// </remarks>
    public override bool IsEnabled
    {
        get
        {
            if (!_commandAvailable.WasEnsured)
                _commandAvailable.Set(CanExecute);

            return base.IsEnabled && _commandAvailable.NewValue;
        }
        set => base.IsEnabled = value;
    }

    /// <summary>
    /// Gets whether a pointer or keyboard activation is currently held.
    /// </summary>
    /// <remarks>
    /// Pointer activation remains held only while the pointer is over
    /// the control. Keyboard activation remains held until the matching
    /// key is released or the interaction is cancelled.
    /// </remarks>
    public virtual bool IsHeld => (_pointerArmed && IsPointerOver) || _keyArmed.HasValue;

    /// <summary>
    /// Gets whether the button was activated during the current update frame.
    /// </summary>
    public bool IsPressed
    {
        get => _isPressed;
        private set => SetNotify(ref _isPressed, value, PressedArgs);
    }

    /// <summary>
    /// Gets whether a held activation input was released during
    /// the current update frame.
    /// </summary>
    public bool IsReleased
    {
        get => _isReleased;
        private set => SetNotify(ref _isReleased, value, ReleasedArgs);
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Button";

    /// <summary>
    /// Gets or sets the effective command and notifies listeners when its value changes.
    /// </summary>
    internal ICommand? ConfigCommand
    {
        get => _styleCommand.Value;
        set
        {
            if (_styleCommand.SetLocal(value))
                NotifyPropertyChanged(CommandChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the effective command parameter and notifies listeners when it changes.
    /// </summary>
    internal object? ConfigCommandParameter
    {
        get => _styleCommandParameter.Value;
        set
        {
            if (_styleCommandParameter.SetLocal(value))
                NotifyPropertyChanged(CommandParameterChangedArgs);
        }
    }
}

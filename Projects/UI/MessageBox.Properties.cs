using Sachssoft.Engine;

using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Controls;

public sealed partial class MessageBox
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "MessageBox";

    /// <summary>
    /// Gets or sets the factory invoked on opening for each configured response. The factory must return a new unparented button; the message box attaches its result action.
    /// </summary>
    public Func<DialogResult, string, Button>? ActionButtonFactory
    {
        get => _actionButtonFactory;
        set => SetNotify(ref _actionButtonFactory, value, ActionButtonFactoryChangedArgs);
    }

    /// <summary>Gets the response-button panel for individual layout and spacing customization.</summary>
    public WrapPanel ActionButtons => _buttons;

    /// <summary>
    /// Gets or sets the message displayed in the dialog.
    /// </summary>
    public string Message
    {
        get => ConfigMessage;
        set => ConfigMessage = value;
    }

    /// <summary>
    /// Gets or sets the combination of response buttons displayed in the dialog.
    /// </summary>
    public MessageBoxButtons Buttons
    {
        get => ConfigButtons;
        set => ConfigButtons = value;
    }

    /// <summary>
    /// Gets or sets the semantic icon displayed alongside the message. The skin supplies its appearance when available; otherwise a procedural icon is drawn.
    /// </summary>
    public MessageBoxIcon Icon
    {
        get => ConfigIcon;
        set => ConfigIcon = value;
    }

    /// <summary>
    /// Gets or sets the message value used by the dialog.
    /// </summary>
    internal string ConfigMessage
    {
        get => _storedMessage;
        set => SetNotify(ref _storedMessage, value, MessageStorageArgs);
    }

    /// <summary>
    /// Gets or sets the button configuration used by the dialog.
    /// </summary>
    internal MessageBoxButtons ConfigButtons
    {
        get => _storedButtons;
        set => SetNotify(ref _storedButtons, value, ButtonsStorageArgs);
    }

    /// <summary>
    /// Gets or sets the semantic icon configuration used by the dialog.
    /// </summary>
    internal MessageBoxIcon ConfigIcon
    {
        get => _storedIcon;
        set => SetNotify(ref _storedIcon, value, IconStorageArgs);
    }
}

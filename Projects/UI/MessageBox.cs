using Sachssoft.Engine;

using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Represents a modal dialog that displays a message, a semantic icon,
/// and a configurable set of response buttons.
/// </summary>
/// <remarks>
/// A message box can be displayed asynchronously using <see cref="ShowAsync"/>
/// or through a completion callback using <see cref="Show"/>.
/// </remarks>
public sealed partial class MessageBox : Dialog
{
    /// <summary>Caches the action-button factory change notification.</summary>
    private static readonly PropertyChangedEventArgs ActionButtonFactoryChangedArgs = new(nameof(ActionButtonFactory));

    /// <summary>Identifies changes to Buttons.</summary>
    private static readonly PropertyChangedEventArgs ButtonsStorageArgs = new(nameof(Buttons));

    /// <summary>Identifies changes to Icon.</summary>
    private static readonly PropertyChangedEventArgs IconStorageArgs = new(nameof(Icon));

    /// <summary>Identifies changes to Message.</summary>
    private static readonly PropertyChangedEventArgs MessageStorageArgs = new(nameof(Message));

    /// <summary>Retains the label presenting the message.</summary>
    private readonly Label _message;

    /// <summary>Retains the panel hosting the dialog action buttons.</summary>
    private readonly WrapPanel _buttons;

    /// <summary>Stores the optional typed factory for generating response buttons.</summary>
    private Func<DialogResult, string, Button>? _actionButtonFactory;

    /// <summary>Stores the requested combination of action buttons.</summary>
    private MessageBoxButtons _storedButtons = MessageBoxButtons.OK;

    /// <summary>Stores the requested message icon.</summary>
    private MessageBoxIcon _storedIcon = MessageBoxIcon.Information;

    /// <summary>Stores the message displayed when the dialog opens.</summary>
    private string _storedMessage = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBox"/> class.
    /// </summary>
    public MessageBox()
    {
        _message = new Label
        {
            WrapText = true,
            HorizontalAlignment = LayoutAlignment.Stretch
        };

        _buttons = new WrapPanel
        {
            Spacing = 8
        };

        Content = new MessageBoxLayout(this, _message, _buttons);
    }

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

    /// <summary>Gets or sets the OKText caption used by the dialog.</summary>
    public string OKText { get; set; } = "OK";

    /// <summary>Gets or sets the CancelText caption used by the dialog.</summary>
    public string CancelText { get; set; } = "Cancel";

    /// <summary>Gets or sets the YesText caption used by the dialog.</summary>
    public string YesText { get; set; } = "Yes";

    /// <summary>Gets or sets the NoText caption used by the dialog.</summary>
    public string NoText { get; set; } = "No";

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

    /// <summary>
    /// Displays a message box asynchronously and returns its result when closed.
    /// </summary>
    public static Task<DialogResult> ShowAsync(
        Workspace root,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.Information)
    {
        return Create(message, title, buttons, icon).ShowAsync(root);
    }

    /// <summary>
    /// Displays a message box and optionally invokes a callback when it closes.
    /// </summary>
    /// <param name="root">The workspace in which to display the message box.</param>
    /// <param name="message">The message to display.</param>
    /// <param name="completed">An optional callback invoked when the dialog closes.</param>
    /// <param name="title">The title displayed in the dialog header.</param>
    /// <param name="buttons">The combination of response buttons to display.</param>
    /// <param name="icon">The semantic icon displayed alongside the message.</param>
    public static void Show(
        Workspace root,
        string message,
        Action<DialogResult>? completed = null,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.Information)
    {
        var dialog = Create(message, title, buttons, icon);

        if (completed is not null)
            dialog.Show(root, completed);
        else
            _ = dialog.ShowAsync(root);
    }

    /// <summary>
    /// Creates a message box with the specified configuration.
    /// </summary>
    /// <param name="message">The message to display.</param>
    /// <param name="title">The title displayed in the dialog header.</param>
    /// <param name="buttons">The combination of response buttons to display.</param>
    /// <param name="icon">The semantic icon displayed alongside the message.</param>
    /// <returns>A configured message box instance.</returns>
    private static MessageBox Create(
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon)
    {
        return new MessageBox
        {
            Title = title,
            Message = message,
            Buttons = buttons,
            Icon = icon
        };
    }

    /// <inheritdoc/>
    protected override void OnOpening()
    {
        base.OnOpening();

        _message.Text = ConfigMessage;
        _buttons.Clear();
        DefaultButton = null;

        void Add(string text, DialogResult result)
        {
            var button = ActionButtonFactory is { } factory
                ? factory(result, text) ?? throw new InvalidOperationException("The response factory must return a button.")
                : new Button
            {
                Content = new TextBlock
                {
                    Text = text
                },
                StyleId = "MessageBox.ActionButton",
                ToolTip = text
            };

            button.Clicked += (_, _) => Complete(result);

            _buttons.Add(button);
            DefaultButton ??= button;
        }

        switch (ConfigButtons)
        {
            case MessageBoxButtons.OK:
                Add(OKText, DialogResult.OK);
                break;

            case MessageBoxButtons.OKCancel:
                Add(OKText, DialogResult.OK);
                Add(CancelText, DialogResult.Cancel);
                break;

            case MessageBoxButtons.YesNo:
                Add(YesText, DialogResult.Yes);
                Add(NoText, DialogResult.No);
                break;

            case MessageBoxButtons.YesNoCancel:
                Add(YesText, DialogResult.Yes);
                Add(NoText, DialogResult.No);
                Add(CancelText, DialogResult.Cancel);
                break;

            default:
                throw new InvalidOperationException("Invalid message box buttons.");
        }
    }

    /// <inheritdoc/>
    protected override void OnAccept()
    {
        base.OnAccept();
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        return base.IsStyleLocal(property);
    }

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        base.ResetStyleProperty(property);
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
    }
}

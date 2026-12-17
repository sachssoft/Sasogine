using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Inspection;
/// <summary>
/// Opens the trailing property menu without polling values or allocating during unchanged updates.
/// </summary>
public sealed partial class InspectorPropertyMenu : Button
{
    /// <summary>Identifies changes to ResetAction.</summary>
    private static readonly PropertyChangedEventArgs ResetActionArgs = new(nameof(ResetAction));

    /// <summary>Stores menu.</summary>
    private readonly ContextMenu _menu = new()
    {
        UseSkin = false,
        Background = new Color(28, 31, 38),
        HoverBackground = new Color(53, 59, 70),
        TextColor = new Color(230, 233, 239),
        DisabledTextColor = new Color(115, 121, 132),
        BorderColor = new Color(65, 71, 83),
        BorderThickness = 1
    };

    /// <summary>Stores editor.</summary>
    private readonly Control _editor;

    /// <summary>Stores actions.</summary>
    private readonly IInspectorPropertyActions? _actions;

    /// <summary>Stores inspector.</summary>
    private readonly InspectorView _inspector;

    /// <summary>Retains the reset menu item.</summary>
    private readonly MenuItem _reset = new()
    {
        Text = "Reset"
    };

    /// <summary>Retains the copy menu item.</summary>
    private readonly MenuItem _copy = new()
    {
        Text = "Copy value"
    };

    /// <summary>Retains the paste menu item.</summary>
    private readonly MenuItem _paste = new()
    {
        Text = "Paste value"
    };

    /// <summary>Stores reset action.</summary>
    private Action? _resetAction;

    /// <summary>Stores read only.</summary>
    private bool _readOnly;

    internal InspectorPropertyMenu(InspectorView inspector, Control editor, IInspectorPropertyActions? actions)
    {
        _inspector = inspector;
        _editor = editor;
        _actions = actions;
        ToolTip = "Property actions";
        _reset.Action = ResetValue;
        _copy.Action = CopyValue;
        _paste.Action = PasteValue;
        _menu.Items.Add(_reset);
        _menu.Items.Add(_copy);
        _menu.Items.Add(_paste);
    }

    /// <summary>
    /// Restores the configured default or invokes the explicit style-reset callback.
    /// </summary>
    public void ResetValue()
    {
        if (!CanReset)
            return;
        if (ResetAction is Action reset)
            reset();
        else
            _actions!.Reset();
    }

    /// <summary>
    /// Copies the complete typed value to the registry-local property clipboard.
    /// </summary>
    public void CopyValue()
    {
        if (CanCopy)
            _actions!.Copy(Workspace!.Registry.InspectorClipboard);
    }

    /// <summary>
    /// Pastes a matching typed value; incompatible values leave the model unchanged.
    /// </summary>
    public void PasteValue()
    {
        if (CanPaste)
            _actions!.Paste(Workspace!.Registry.InspectorClipboard);
    }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        RaiseClicked();
        if (!IsCurrent || !IsVisible || _menu.Workspace is not null)
            return;
        // Availability is evaluated only when opening or executing the menu.
        _reset.IsEnabled = CanReset;
        _copy.IsEnabled = CanCopy;
        _paste.IsEnabled = CanPaste;
        _menu.Show(Workspace!, new Vector2(Bounds.Right, Bounds.Bottom), this);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        Color background = !IsAvailable() ? DisabledBackground : IsHeld ? PressedBackground : IsPointerOver ? HoverBackground : Background;
        context.FillRectangle(LocalBounds, background);
        Color color = IsAvailable() ? TextColor : DisabledTextColor;
        float x = Bounds.Width / 2 - 1.5f, y = Bounds.Height / 2 - 7.5f;
        for (int i = 0; i < 3; i++)
            context.FillRectangle(new Bounds2(x, y + i * 6, 3, 3), color);
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        if (_menu.Workspace is Workspace owner)
            owner.ClosePopup(_menu);
        base.OnDetached();
    }

    internal void SetMenuVisible(bool visible)
    {
        if (!visible && _menu.Workspace is Workspace owner)
            owner.ClosePopup(_menu);
        IsVisible = visible;
        if (Parent is not Grid row)
            return;
        if (!visible && row.Columns.Count == 3)
        {
            row.Cells.Put(this, column: 1);
            row.Columns.RemoveAt(2);
        }
        else if (visible && row.Columns.Count == 2)
        {
            row.Columns.Add(new GridColumn { Width = new GridLength(26) });
            row.Cells.Put(this, column: 2);
        }
    }

    internal void SetReadOnly() => _readOnly = true;

    internal void SetDefault<T>(T value)
    {
        if (_actions is not InspectorPropertyActions<T> typed)
            throw new ArgumentException("The default value must have the exact bound property type.", nameof(value));
        typed.SetDefault(value);
    }
}

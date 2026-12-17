using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Inspection;

public sealed partial class InspectorPropertyMenu
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "Inspector.PropertyMenu";

    /// <inheritdoc/>
    protected override bool UseSkinFocus => false;

    /// <summary>
    /// Gets the menu. Applications may append type-specific commands.
    /// </summary>
    public ContextMenu Menu => _menu;

    /// <summary>
    /// Gets or sets an explicit reset override, for example removing a control's local style assignment.
    /// </summary>
    public  Action? ResetAction
    {
        get => _resetAction;
        set => SetNotify(ref _resetAction, value, ResetActionArgs);
    }

    /// <summary>
    /// Gets whether a reset action is available for the current attached field.
    /// </summary>
    public bool CanReset => !_readOnly && IsCurrent && (_actions is not null || ResetAction is not null);

    /// <summary>
    /// Gets whether this field has typed copy support.
    /// </summary>
    public bool CanCopy => IsCurrent && _actions is not null;

    /// <summary>
    /// Gets whether the clipboard contains the exact property type.
    /// </summary>
    public bool CanPaste => !_readOnly && IsCurrent && Workspace is Workspace owner && (_actions?.CanPaste(owner.Registry.InspectorClipboard) ?? false);

    private bool IsCurrent => Workspace is not null && _inspector.OwnsMenu(_editor, this);
}

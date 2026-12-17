
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class DropDownButton
{
    /// <summary>
    /// Gets or sets the context menu displayed when the button is activated.
    /// </summary>
    /// <remarks>
    /// The menu must not already be attached to a workspace
    /// when <see cref="OpenMenu"/> is called.
    /// </remarks>
    public ContextMenu? Menu
    {
        get => _menu;
        set => SetNotify(ref _menu, value, MenuArgs);
    }

    /// <summary>
    /// Gets whether this button opened its menu during the current update frame.
    /// </summary>
    /// <remarks>
    /// This value is reset at the beginning of each frame.
    /// </remarks>
    public bool WasOpened { get; private set; }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "DropDownButton";
}

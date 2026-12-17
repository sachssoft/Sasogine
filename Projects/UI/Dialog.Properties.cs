
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Controls;

public partial class Dialog
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Dialog);

    /// <summary>
    /// Gets whether the dialog is currently open.
    /// </summary>
    public bool IsOpen
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets the result of the most recent dialog interaction.
    /// </summary>
    /// <remarks>
    /// The result is reset to <see cref="DialogResult.None"/> when the dialog
    /// is prepared for display.
    /// </remarks>
    public DialogResult Result
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets or sets the button activated when the user accepts the dialog.
    /// </summary>
    public Button? DefaultButton
    {
        get;
        set;
    }
}

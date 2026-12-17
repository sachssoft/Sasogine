using Microsoft.Xna.Framework;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A radio selection rendered as a toggle button.
/// </summary>
public sealed partial class SelectorButton : RadioButton
{
    /// <summary>
    /// Initializes a new selector button instance.
    /// </summary>
    public SelectorButton() : base()
    {
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        if (!context.DrawSkinPart(this, "Background", LocalBounds, SelectionState))
            context.FillRectangle(LocalBounds, IsChecked == true ? PressedBackground : Background);
    }
}

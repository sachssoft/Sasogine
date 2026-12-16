using System;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Controls.Drawing;

namespace Sachssoft.Engine.Controls.Brushes;

/// <summary>
/// Fills a rectangular control area with a single premultiplied color.
/// </summary>
public sealed class SolidColorBrush : Brush
{
    /// <summary>
    /// Initializes a brush with the specified premultiplied color.
    /// </summary>
    /// <param name="color">The fill color in premultiplied alpha representation.</param>
    public SolidColorBrush(Color color)
    {
        Color = color;
    }

    /// <summary>
    /// Gets or sets the premultiplied fill color before brush and control opacity are applied.
    /// </summary>
    public Color Color
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public override void Draw(ControlDrawContext context, Bounds2 destination)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (Opacity == 0f || Color.A == 0)
            return;

        context.FillRectangle(destination, Color * Opacity);
    }
}

using System;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Controls.Drawing;

namespace Sachssoft.Engine.Controls.Brushes;

/// <summary>
/// Fills a rectangular control area with a single premultiplied color.
/// </summary>
public sealed class SolidColorBrush : Brush
{
    /// <summary>Stores the premultiplied fill color.</summary>
    private Color _color;

    /// <summary>Identifies changes to the fill color.</summary>
    private static readonly PropertyChangedEventArgs ColorChangedArgs = new(nameof(Color));

    /// <summary>
    /// Initializes a brush with the specified premultiplied color.
    /// </summary>
    /// <param name="color">The fill color in premultiplied alpha representation.</param>
    public SolidColorBrush(Color color)
    {
        _color = color;
    }

    /// <summary>
    /// Gets or sets the premultiplied fill color before brush and control opacity are applied.
    /// </summary>
    public Color Color
    {
        get => _color;
        set => SetNotify(ref _color, value, ColorChangedArgs);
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

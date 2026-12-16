using Microsoft.Xna.Framework;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Engine.Graphics.Paints;

/// <summary>
/// Defines a paint that renders shape geometry using a solid vertex color.
/// </summary>
public sealed class SolidColorPaint : ShapePaint
{
    /// <summary>
    /// Initializes a new solid color paint.
    /// </summary>
    /// <param name="color">The color used by the paint.</param>
    public SolidColorPaint(Color color)
    {
        Color = color;
    }

    /// <summary>
    /// Gets or sets the color used by the paint.
    /// </summary>
    public Color Color
    {
        get;
        set;
    }

    /// <inheritdoc/>
    protected internal override void Apply(
        ref ShapeVertex vertex,
        in PaintVertexContext context)
    {
        vertex.Color = Color;
        vertex.TextureCoordinate = context.TextureCoordinate;
    }

    /// <inheritdoc/>
    protected internal override bool CanBatchWith(ShapePaint other) =>
        other is SolidColorPaint;
}

using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Engine.Graphics.Paints;

/// <summary>
/// Defines how shape geometry is filled or stroked.
/// </summary>
public abstract class ShapePaint
{
    /// <summary>
    /// Applies paint-specific values to a shape vertex.
    /// </summary>
    /// <param name="vertex">The vertex to modify.</param>
    /// <param name="context">The coordinates associated with the vertex.</param>
    protected internal abstract void Apply(
        ref ShapeVertex vertex,
        in PaintVertexContext context);

    /// <summary>
    /// Configures shader state required by this paint before the shader is applied.
    /// </summary>
    /// <param name="shader">The shader used by the shape batch.</param>
    protected internal virtual void ConfigureShader(IShader shader)
    {
    }

    /// <summary>
    /// Applies graphics-device state required by this paint immediately before drawing.
    /// </summary>
    /// <param name="graphicsDevice">The graphics device used for rendering.</param>
    protected internal virtual void ApplyDeviceState(GraphicsDevice graphicsDevice)
    {
    }

    /// <summary>
    /// Determines whether this paint can be rendered in the same draw command
    /// as the specified paint.
    /// </summary>
    /// <param name="other">The paint to compare with this paint.</param>
    /// <returns>
    /// <see langword="true"/> when both paints use compatible render state;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    protected internal virtual bool CanBatchWith(ShapePaint other) =>
        ReferenceEquals(this, other);
}

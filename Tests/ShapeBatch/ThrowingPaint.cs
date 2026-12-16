using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Paints;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Sasogine.ShapeBatchTests;

/// <summary>Simulates a custom paint failing after geometry has already started.</summary>
internal sealed class ThrowingPaint : ShapePaint
{
    /// <inheritdoc/>
    protected internal override void Apply(ref ShapeVertex vertex, in PaintVertexContext context) =>
        throw new InvalidOperationException("Intentional paint failure.");
}

using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>Draws a freehand stroke using connected raster segments between cursor positions.</summary>
public sealed class Pencil : TileDrawingShape
{
    /// <inheritdoc/>
    public override bool IsContinuous => true;

    /// <inheritdoc/>
    public override IEnumerable<Coordinate2> GetCells(TileDrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return TileDrawingRasterizer.Line(context.Start, context.End);
    }
}

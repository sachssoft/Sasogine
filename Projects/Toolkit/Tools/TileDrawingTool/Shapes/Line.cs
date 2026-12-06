using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>Draws a connected raster line between two grid cells.</summary>
public sealed class Line : TileDrawingShape
{
    /// <inheritdoc/>
    public override IEnumerable<Coordinate2> GetCells(TileDrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return TileDrawingRasterizer.Line(context.Start, context.End);
    }
}

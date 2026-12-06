using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>Draws a triangular outline or area with an apex at the upper center of the drag bounds.</summary>
public sealed class Triangle : TileDrawingShape
{
    /// <summary>Gets or sets whether to include the triangle's interior cells.</summary>
    public bool IsFilled
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public override IEnumerable<Coordinate2> GetCells(TileDrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        int left = Math.Min(context.Start.X, context.End.X);
        int right = Math.Max(context.Start.X, context.End.X);
        int top = Math.Min(context.Start.Y, context.End.Y);
        int bottom = Math.Max(context.Start.Y, context.End.Y);
        int center = (int)(left + ((long)right - left) / 2);

        return TileDrawingRasterizer.Polygon(
            [new Coordinate2(center, top), new Coordinate2(right, bottom), new Coordinate2(left, bottom)], IsFilled);
    }
}

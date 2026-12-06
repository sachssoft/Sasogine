using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>
/// Draws a circle in a square anchored at the first corner cell.
/// The larger drag axis determines the side length.
/// </summary>
public sealed class Circle : TileDrawingShape
{
    /// <summary>Gets or sets whether to include the circle's interior cells.</summary>
    public bool IsFilled
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public override IEnumerable<Coordinate2> GetCells(TileDrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        long dx = (long)context.End.X - context.Start.X;
        long dy = (long)context.End.Y - context.Start.Y;
        long extent = Math.Max(Math.Abs(dx), Math.Abs(dy));
        long availableX = dx < 0 ? (long)context.Start.X - int.MinValue : (long)int.MaxValue - context.Start.X;
        long availableY = dy < 0 ? (long)context.Start.Y - int.MinValue : (long)int.MaxValue - context.Start.Y;
        extent = Math.Min(extent, Math.Min(availableX, availableY));

        var end = new Coordinate2(
            (int)(context.Start.X + (dx < 0 ? -extent : extent)),
            (int)(context.Start.Y + (dy < 0 ? -extent : extent)));

        return TileDrawingRasterizer.Ellipse(context.Start, end, IsFilled);
    }
}

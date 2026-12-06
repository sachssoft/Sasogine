using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>Draws a rectangular outline or area between two inclusive corner cells.</summary>
public sealed class Rectangle : TileDrawingShape
{
    /// <summary>Gets or sets whether to include the rectangle's interior cells.</summary>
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

        for (long y = top; y <= bottom; y++)
        {
            if (IsFilled || y == top || y == bottom)
            {
                for (long x = left; x <= right; x++)
                    yield return new Coordinate2((int)x, (int)y);
            }
            else
            {
                yield return new Coordinate2(left, (int)y);

                if (right != left)
                    yield return new Coordinate2(right, (int)y);
            }
        }
    }
}

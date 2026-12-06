using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>Draws an elliptical outline or area within two inclusive corner cells.</summary>
public sealed class Ellipse : TileDrawingShape
{
    /// <summary>Gets or sets whether to include the ellipse's interior cells.</summary>
    public bool IsFilled
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public override IEnumerable<Coordinate2> GetCells(TileDrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return TileDrawingRasterizer.Ellipse(context.Start, context.End, IsFilled);
    }
}

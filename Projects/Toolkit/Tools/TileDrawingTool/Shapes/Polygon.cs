using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>
/// Draws a polygon through the initial cell, any intermediate vertices, and the final cursor cell.
/// </summary>
public sealed class Polygon : TileDrawingShape
{
    /// <summary>Gets or sets whether to fill the polygon using the even-odd rule.</summary>
    public bool IsFilled
    {
        get;
        set;
    }

    /// <summary>
    /// Gets the editable intermediate vertices in drawing order, in absolute grid coordinates.
    /// </summary>
    public IList<Coordinate2> Vertices
    {
        get;
    } = new List<Coordinate2>();

    /// <inheritdoc/>
    public override IEnumerable<Coordinate2> GetCells(TileDrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var vertices = new List<Coordinate2>(Vertices.Count + 2) { context.Start };
        vertices.AddRange(Vertices);
        vertices.Add(context.End);

        return TileDrawingRasterizer.Polygon(vertices, IsFilled);
    }
}

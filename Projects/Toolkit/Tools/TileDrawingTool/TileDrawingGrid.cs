using Microsoft.Xna.Framework;
using System;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Converts between world positions and an orthogonal tile drawing grid.
/// </summary>
/// <remarks>
/// The grid origin is the location of cell zero's anchor, using the same normalized
/// grid pivot convention as the orthogonal tile batch.
/// </remarks>
public sealed class TileDrawingGrid
{
    /// <summary>
    /// Initializes a grid with a configurable normalized cell anchor.
    /// </summary>
    /// <param name="tileSize">The finite positive size of each cell in world units.</param>
    /// <param name="origin">The world position of the zero cell's anchor.</param>
    /// <param name="gridPivot">The normalized anchor inside each cell.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for invalid sizes, origins or pivots.</exception>
    public TileDrawingGrid(Size2 tileSize, Point2 origin, Vector2 gridPivot)
    {
        if (!float.IsFinite(tileSize.Width) || !float.IsFinite(tileSize.Height) ||
            tileSize.Width <= 0f || tileSize.Height <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(tileSize));
        }

        if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y))
            throw new ArgumentOutOfRangeException(nameof(origin));

        if (!float.IsFinite(gridPivot.X) || !float.IsFinite(gridPivot.Y) ||
            gridPivot.X < 0f || gridPivot.X > 1f || gridPivot.Y < 0f || gridPivot.Y > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(gridPivot));
        }

        TileSize = tileSize;
        Origin = origin;
        GridPivot = gridPivot;
    }

    /// <summary>
    /// Initializes a grid with a top-left anchor and a zero world origin.
    /// </summary>
    /// <param name="tileSize">The finite positive size of each cell in world units.</param>
    public TileDrawingGrid(Size2 tileSize)
        : this(tileSize, Point2.Zero, Vector2.Zero)
    {
    }

    /// <summary>Gets the world-space size of a grid cell.</summary>
    public Size2 TileSize
    {
        get;
    }

    /// <summary>Gets the world position of the zero cell's anchor.</summary>
    public Point2 Origin
    {
        get;
    }

    /// <summary>Gets the normalized anchor inside each cell.</summary>
    public Vector2 GridPivot
    {
        get;
    }

    /// <summary>
    /// Converts a world position to its containing cell using floor-based division.
    /// </summary>
    /// <param name="position">The world position to convert.</param>
    /// <param name="cell">The containing cell, or the zero coordinate on failure.</param>
    /// <returns>Whether the position maps to a representable integer coordinate.</returns>
    public bool TryGetCell(Point2 position, out Coordinate2 cell)
    {
        double x = Math.Floor(((double)position.X - Origin.X) / TileSize.Width + GridPivot.X);
        double y = Math.Floor(((double)position.Y - Origin.Y) / TileSize.Height + GridPivot.Y);

        if (!double.IsFinite(x) || !double.IsFinite(y) ||
            x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
        {
            cell = Coordinate2.Zero;
            return false;
        }

        cell = new Coordinate2((int)x, (int)y);
        return true;
    }

    /// <summary>
    /// Gets the world bounds of the specified cell.
    /// </summary>
    /// <param name="cell">The grid coordinate.</param>
    /// <returns>The cell's world-space bounding rectangle.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the cell cannot be represented by finite single-precision bounds.
    /// </exception>
    public Bounds2 GetCellBounds(Coordinate2 cell)
    {
        float x = (float)(Origin.X + ((double)cell.X - GridPivot.X) * TileSize.Width);
        float y = (float)(Origin.Y + ((double)cell.Y - GridPivot.Y) * TileSize.Height);
        var bounds = new Bounds2(x, y, TileSize.Width, TileSize.Height);

        if (!float.IsFinite(bounds.Left) || !float.IsFinite(bounds.Top) ||
            !float.IsFinite(bounds.Right) || !float.IsFinite(bounds.Bottom) ||
            bounds.Width <= 0f || bounds.Height <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(cell));
        }

        return bounds;
    }
}

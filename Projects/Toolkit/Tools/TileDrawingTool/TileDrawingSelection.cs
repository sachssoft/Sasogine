using System;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Describes an inclusive rectangular selection in one tile layer.</summary>
public readonly struct TileDrawingSelection
{
    /// <summary>Initializes a rectangular tile selection.</summary>
    /// <param name="layerIndex">The application-defined layer index.</param>
    /// <param name="start">The first corner cell.</param>
    /// <param name="end">The opposite corner cell.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the layer index is negative.</exception>
    public TileDrawingSelection(int layerIndex, Coordinate2 start, Coordinate2 end)
    {
        if (layerIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(layerIndex));

        LayerIndex = layerIndex;
        TopLeft = new Coordinate2(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y));
        BottomRight = new Coordinate2(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
    }

    /// <summary>Gets the layer containing the selection.</summary>
    public int LayerIndex
    {
        get;
    }

    /// <summary>Gets the inclusive top-left cell.</summary>
    public Coordinate2 TopLeft
    {
        get;
    }

    /// <summary>Gets the inclusive bottom-right cell.</summary>
    public Coordinate2 BottomRight
    {
        get;
    }

    /// <summary>Gets the inclusive width in grid cells.</summary>
    public long Width => (long)BottomRight.X - TopLeft.X + 1L;

    /// <summary>Gets the inclusive height in grid cells.</summary>
    public long Height => (long)BottomRight.Y - TopLeft.Y + 1L;

    /// <summary>Checks whether a coordinate is within the selected rectangle.</summary>
    /// <param name="cell">The coordinate to check.</param>
    /// <returns>Whether the cell is contained in the selection.</returns>
    public bool Contains(Coordinate2 cell)
        => cell.X >= TopLeft.X && cell.X <= BottomRight.X &&
            cell.Y >= TopLeft.Y && cell.Y <= BottomRight.Y;

    /// <summary>Checks the selected dimensions against a finite operation limit.</summary>
    /// <param name="maximumCells">The maximum permitted number of selected cells.</param>
    /// <param name="size">The representable dimensions, or zero when the operation is too large.</param>
    /// <returns>Whether the rectangle fits within the cell limit.</returns>
    public bool TryGetSize(int maximumCells, out Coordinate2 size)
    {
        if (maximumCells <= 0 || Width > maximumCells || Height > maximumCells || Width * Height > maximumCells)
        {
            size = Coordinate2.Zero;
            return false;
        }

        size = new Coordinate2((int)Width, (int)Height);
        return true;
    }
}

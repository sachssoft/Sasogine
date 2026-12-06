using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Fills;

/// <summary>Defines an extensible, read-only search for a tile drawing region.</summary>
public abstract class TileDrawingFill
{
    /// <summary>The maximum number of cells inspected in a fill search.</summary>
    private int _maximumSearchCells = 1000000;

    /// <summary>
    /// Gets or sets the maximum number of cells inspected by a fill operation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not positive.</exception>
    public int MaximumSearchCells
    {
        get => _maximumSearchCells;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            _maximumSearchCells = value;
        }
    }

    /// <summary>
    /// Determines the complete fill region without modifying the tile map.
    /// </summary>
    /// <param name="context">The operation whose start cell seeds the fill.</param>
    /// <param name="handler">The application-owned tile map and matching rules.</param>
    /// <param name="maximumCells">The maximum number of cells permitted in the result.</param>
    /// <param name="cells">The complete region, or an empty list if a limit was exceeded.</param>
    /// <returns>Whether the search completed within its configured limits.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the result limit is not positive.</exception>
    public bool TryGetCells(TileDrawingContext context, ITileDrawingFillHandler handler,
        int maximumCells, out IReadOnlyList<Coordinate2> cells)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(handler);

        if (maximumCells <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumCells));

        var result = new List<Coordinate2>();

        if (!TryCollectCells(context, handler, maximumCells, result) || result.Count > maximumCells)
        {
            cells = Array.Empty<Coordinate2>();
            return false;
        }

        cells = result.AsReadOnly();
        return true;
    }

    /// <summary>Collects candidate cells until the region is complete or a limit is exceeded.</summary>
    /// <param name="context">The fill operation.</param>
    /// <param name="handler">The tile map and tile matching rules.</param>
    /// <param name="maximumCells">The maximum number of result cells.</param>
    /// <param name="result">The collection receiving the fill region.</param>
    /// <returns>Whether the entire search completed.</returns>
    /// <remarks>Implementations must honor both the result limit and the maximum search cell count.</remarks>
    protected abstract bool TryCollectCells(TileDrawingContext context, ITileDrawingFillHandler handler,
        int maximumCells, List<Coordinate2> result);
}

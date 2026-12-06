using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Fills;

/// <summary>Collects every cell matching the seed tile within the application's finite layer search domain.</summary>
public sealed class ReplaceAll : TileDrawingFill
{
    /// <inheritdoc/>
    protected override bool TryCollectCells(TileDrawingContext context, ITileDrawingFillHandler handler,
        int maximumCells, List<Coordinate2> result)
    {
        if (!handler.TryGetTile(context.LayerIndex, context.Start, out var seedTile))
            return true;

        int inspected = 0;

        foreach (var cell in handler.EnumerateCells(context.LayerIndex))
        {
            if (inspected == MaximumSearchCells)
                return false;

            inspected++;

            if (!handler.TryGetTile(context.LayerIndex, cell, out var tile) || !handler.TilesMatch(tile, seedTile))
                continue;

            if (result.Count == maximumCells)
                return false;

            result.Add(cell);
        }

        return true;
    }
}

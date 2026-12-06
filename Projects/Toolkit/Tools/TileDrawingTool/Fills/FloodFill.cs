using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Fills;

/// <summary>Collects the connected region matching the tile beneath the initial cursor cell.</summary>
public sealed class FloodFill : ConnectedFill
{
    /// <inheritdoc/>
    protected override bool TryCollectCells(TileDrawingContext context, ITileDrawingFillHandler handler,
        int maximumCells, List<Coordinate2> result)
    {
        if (!handler.TryGetTile(context.LayerIndex, context.Start, out var seedTile))
            return true;

        return TryCollectConnected(context, handler, maximumCells,
            tile => handler.TilesMatch(tile, seedTile), result);
    }
}

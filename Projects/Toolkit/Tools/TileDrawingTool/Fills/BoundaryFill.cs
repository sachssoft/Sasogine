using Sachssoft.Engine.World.Tiles;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Fills;

/// <summary>Collects connected cells until a specified boundary tile or the map boundary is reached.</summary>
public sealed class BoundaryFill : ConnectedFill
{
    /// <summary>
    /// Gets or sets the boundary definition. Null means empty cells form the boundary.
    /// </summary>
    public ITileDefinition? BoundaryTile
    {
        get;
        set;
    }

    /// <inheritdoc/>
    protected override bool TryCollectCells(TileDrawingContext context, ITileDrawingFillHandler handler,
        int maximumCells, List<Coordinate2> result)
    {
        ITileDefinition? boundary = BoundaryTile;
        return TryCollectConnected(context, handler, maximumCells,
            tile => !handler.TilesMatch(tile, boundary), result);
    }
}

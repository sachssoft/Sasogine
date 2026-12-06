using Sachssoft.Engine.World.Tiles;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Fills;

/// <summary>Provides bounded breadth-first traversal for connected fill algorithms.</summary>
public abstract class ConnectedFill : TileDrawingFill
{
    /// <summary>
    /// Gets or sets whether cells touching only at a corner belong to the same connected region.
    /// </summary>
    public bool IncludeDiagonals
    {
        get;
        set;
    }

    /// <summary>Collects connected cells that satisfy the specified tile predicate.</summary>
    /// <param name="context">The operation containing the seed cell and layer.</param>
    /// <param name="handler">The application-owned tile map.</param>
    /// <param name="maximumCells">The maximum number of result cells.</param>
    /// <param name="matches">The predicate identifying traversable cells.</param>
    /// <param name="result">The collection receiving the matching cells.</param>
    /// <returns>Whether the complete connected region was collected within both limits.</returns>
    protected bool TryCollectConnected(TileDrawingContext context, ITileDrawingFillHandler handler,
        int maximumCells, Func<ITileDefinition?, bool> matches, List<Coordinate2> result)
    {
        var visited = new HashSet<Coordinate2> { context.Start };
        var pending = new Queue<Coordinate2>();
        pending.Enqueue(context.Start);

        while (pending.Count > 0)
        {
            Coordinate2 cell = pending.Dequeue();

            if (!handler.TryGetTile(context.LayerIndex, cell, out var tile) || !matches(tile))
                continue;

            if (result.Count == maximumCells)
                return false;

            result.Add(cell);

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx == 0 && dy == 0) || (!IncludeDiagonals && dx != 0 && dy != 0))
                        continue;

                    long x = (long)cell.X + dx;
                    long y = (long)cell.Y + dy;

                    if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
                        continue;

                    var neighbor = new Coordinate2((int)x, (int)y);

                    if (visited.Contains(neighbor))
                        continue;

                    if (visited.Count == MaximumSearchCells)
                        return false;

                    visited.Add(neighbor);
                    pending.Enqueue(neighbor);
                }
            }
        }

        return true;
    }
}

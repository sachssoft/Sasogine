using Sachssoft.Engine.World.Tiles;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Extends the drawing handler with application-defined tile matching and a finite layer search domain.
/// </summary>
public interface ITileDrawingFillHandler : ITileDrawingHandler
{
    /// <summary>
    /// Checks whether two tile definitions belong to the same fill matching category.
    /// </summary>
    /// <param name="first">The first tile definition, or null for an empty cell.</param>
    /// <param name="second">The second tile definition, or null for an empty cell.</param>
    /// <returns>Whether the two cells should be treated as equivalent for fill operations.</returns>
    /// <remarks>The comparison must be stable, symmetric and reflexive during an operation.</remarks>
    bool TilesMatch(ITileDefinition? first, ITileDefinition? second);

    /// <summary>
    /// Enumerates the finite search domain of the specified layer for whole-layer replacement.
    /// </summary>
    /// <param name="layerIndex">The application-defined layer index.</param>
    /// <returns>The addressable grid coordinates in the selected search domain, without duplicates.</returns>
    /// <remarks>
    /// A chunk-based application may restrict the search domain to a selected region or
    /// loaded chunks rather than enumerating an unbounded world.
    /// </remarks>
    IEnumerable<Coordinate2> EnumerateCells(int layerIndex);
}

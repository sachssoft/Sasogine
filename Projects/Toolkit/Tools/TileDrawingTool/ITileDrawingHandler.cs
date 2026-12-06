using Sachssoft.Engine.World.Tiles;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Connects tile drawing operations to an application-owned tile map.
/// </summary>
/// <remarks>
/// The application retains ownership of its layers, tile instances, serialization,
/// placement rules and optional automatic tile updates.
/// </remarks>
public interface ITileDrawingHandler
{
    /// <summary>
    /// Reads the tile definition at an addressable cell in the specified layer.
    /// </summary>
    /// <param name="layerIndex">The application-defined layer index.</param>
    /// <param name="cell">The grid coordinate to read.</param>
    /// <param name="tile">The existing definition, or null if the cell is empty or unavailable.</param>
    /// <returns>True if the cell is addressable, including an empty cell; otherwise false.</returns>
    bool TryGetTile(int layerIndex, Coordinate2 cell, out ITileDefinition? tile);

    /// <summary>
    /// Determines whether a proposed change is permitted without modifying the tile map.
    /// </summary>
    /// <param name="context">The current drawing operation.</param>
    /// <param name="change">The proposed placement or removal.</param>
    /// <returns>Whether the change is permitted.</returns>
    bool CanApplyChange(TileDrawingContext context, TileDrawingChange change);

    /// <summary>
    /// Applies a completed set of proposed changes as one application-owned operation.
    /// </summary>
    /// <param name="context">The completed drawing operation.</param>
    /// <param name="changes">The same proposed changes shown by the drawing preview.</param>
    /// <returns>True if the operation was applied; false if it was rejected without changes.</returns>
    /// <remarks>
    /// Implementations must revalidate the changes before applying them and may record
    /// the operation in an undo history or update neighboring tiles. The supplied tile
    /// definitions are selections, not independently owned runtime tile instances.
    /// Implementations must not retain the supplied collection without copying it.
    /// </remarks>
    bool TryApplyChanges(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes);
}

using Sachssoft.Engine.World.Tiles;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Represents a proposed change to one cell in the active drawing layer.
/// </summary>
public readonly struct TileDrawingChange
{
    /// <summary>
    /// Initializes a proposed tile placement or removal.
    /// </summary>
    /// <param name="cell">The grid coordinate to change.</param>
    /// <param name="tile">The tile definition to place, or null to remove the current tile.</param>
    public TileDrawingChange(Coordinate2 cell, ITileDefinition? tile)
    {
        Cell = cell;
        Tile = tile;
    }

    /// <summary>
    /// Gets the target grid coordinate.
    /// </summary>
    public Coordinate2 Cell
    {
        get;
    }

    /// <summary>
    /// Gets the requested tile definition, or null for removal.
    /// </summary>
    public ITileDefinition? Tile
    {
        get;
    }
}

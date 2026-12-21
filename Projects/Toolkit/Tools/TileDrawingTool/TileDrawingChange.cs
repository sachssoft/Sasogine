using Sachssoft.Engine.World.Tiles;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Represents a proposed change to one cell in the active or explicitly addressed drawing layer.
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

    /// <summary>Initializes a change with an explicit target layer for a multi-layer operation.</summary>
    /// <param name="layerIndex">The nonnegative target layer.</param>
    /// <param name="cell">The grid coordinate to change.</param>
    /// <param name="tile">The tile definition, or null to remove it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when the layer index is negative.</exception>
    public TileDrawingChange(int layerIndex, Coordinate2 cell, ITileDefinition? tile) : this(cell, tile)
    {
        if (layerIndex < 0)
            throw new System.ArgumentOutOfRangeException(nameof(layerIndex));

        LayerIndex = layerIndex;
    }

    /// <summary>Gets the explicit target layer, or null for the existing single-layer operation context.</summary>
    public int? LayerIndex
    {
        get;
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

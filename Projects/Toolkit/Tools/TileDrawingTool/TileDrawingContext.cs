using System;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Describes a tile drawing operation in the active layer's grid coordinates.
/// </summary>
public sealed class TileDrawingContext
{
    /// <summary>
    /// Initializes a tile drawing context for the specified operation.
    /// </summary>
    /// <param name="layerIndex">The application-defined index of the active layer.</param>
    /// <param name="start">The first grid cell of the operation.</param>
    /// <param name="end">The current grid cell of the operation.</param>
    /// <param name="seed">The random seed shared by the preview and the committed operation.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the layer index is negative.</exception>
    public TileDrawingContext(int layerIndex, Coordinate2 start, Coordinate2 end, int seed)
    {
        if (layerIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(layerIndex));

        LayerIndex = layerIndex;
        Start = start;
        End = end;
        Seed = seed;
    }

    /// <summary>
    /// Gets the active layer index captured for the drawing operation.
    /// </summary>
    public int LayerIndex
    {
        get;
    }

    /// <summary>
    /// Gets the first grid cell of the drawing operation.
    /// </summary>
    public Coordinate2 Start
    {
        get;
    }

    /// <summary>
    /// Gets the current or final grid cell of the drawing operation.
    /// </summary>
    public Coordinate2 End
    {
        get;
    }

    /// <summary>
    /// Gets the seed used to keep random placement stable during the operation.
    /// </summary>
    public int Seed
    {
        get;
    }
}

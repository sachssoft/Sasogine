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
        : this(layerIndex, start, end, seed, TileDrawingMode.Draw, false)
    {
    }

    /// <summary>Initializes a context describing the selected tile drawing interaction mode.</summary>
    /// <param name="layerIndex">The application-defined index of the active layer.</param>
    /// <param name="start">The first grid cell of the operation.</param>
    /// <param name="end">The current grid cell of the operation.</param>
    /// <param name="seed">The shared operation seed.</param>
    /// <param name="mode">The active drawing interaction mode.</param>
    /// <param name="isErasing">Whether this is an erasing brush operation.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for an invalid layer index or mode.</exception>
    public TileDrawingContext(int layerIndex, Coordinate2 start, Coordinate2 end, int seed,
        TileDrawingMode mode, bool isErasing)
    {
        if (layerIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(layerIndex));

        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));

        Mode = mode;
        IsErasing = isErasing;
        LayerIndex = layerIndex;
        Start = start;
        End = end;
        Seed = seed;
    }

    /// <summary>Gets the interaction mode of the operation.</summary>
    public TileDrawingMode Mode
    {
        get;
    }

    /// <summary>Gets whether the operation uses the brush to remove tiles.</summary>
    public bool IsErasing
    {
        get;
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

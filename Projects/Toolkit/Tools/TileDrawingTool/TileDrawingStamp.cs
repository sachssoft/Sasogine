using Sachssoft.Engine.World.Tiles;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Represents an immutable rectangular snapshot of tile definitions, including empty cells.</summary>
/// <remarks>Definitions remain application-owned. Placement and runtime tile creation are handled by the drawing handler.</remarks>
public sealed class TileDrawingStamp
{
    /// <summary>The layer-major, row-major tile definitions captured by the stamp.</summary>
    private readonly ITileDefinition?[] _tiles;

    /// <summary>Initializes a standalone stamp from row-major tile definitions.</summary>
    /// <param name="size">The positive width and height in cells.</param>
    /// <param name="tiles">The tile definitions, including null for empty cells.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when dimensions are invalid.</exception>
    /// <exception cref="ArgumentException">Thrown when the tile count does not match the dimensions.</exception>
    public TileDrawingStamp(Coordinate2 size, IReadOnlyList<ITileDefinition?> tiles)
        : this(size, tiles, 1)
    {
    }

    /// <summary>Initializes a stamp from contiguous layers, each stored in row-major order.</summary>
    /// <param name="size">The positive width and height in cells.</param>
    /// <param name="tiles">The complete tile definitions, including empty cells.</param>
    /// <param name="layerCount">The positive number of layers in the stamp.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for invalid dimensions or layer count.</exception>
    /// <exception cref="ArgumentException">Thrown when the tile count does not match the dimensions and layers.</exception>
    public TileDrawingStamp(Coordinate2 size, IReadOnlyList<ITileDefinition?> tiles, int layerCount)
    {
        ArgumentNullException.ThrowIfNull(tiles);

        if (layerCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(layerCount));

        if (size.X <= 0 || size.Y <= 0 || (long)size.X * size.Y > int.MaxValue / layerCount)
            throw new ArgumentOutOfRangeException(nameof(size));

        if (tiles.Count != size.X * size.Y * layerCount)
            throw new ArgumentException("The tile count must match the stamp dimensions.", nameof(tiles));

        Size = size;
        LayerCount = layerCount;
        _tiles = new ITileDefinition?[tiles.Count];

        for (int i = 0; i < tiles.Count; i++)
            _tiles[i] = tiles[i];
    }

    /// <summary>Gets the stamp dimensions in grid cells.</summary>
    public Coordinate2 Size
    {
        get;
    }

    /// <summary>Gets the number of layers in the stamp. Multi-layer stamps retain their original layer indices.</summary>
    public int LayerCount
    {
        get;
    }

    /// <summary>Gets the tile in the first layer at the specified local stamp coordinate.</summary>
    /// <param name="x">The zero-based column.</param>
    /// <param name="y">The zero-based row.</param>
    /// <returns>The tile definition, or null for an empty cell.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a coordinate is outside the stamp.</exception>
    public ITileDefinition? GetTile(int x, int y) => GetTile(0, x, y);

    /// <summary>Gets the tile at the specified local layer and cell.</summary>
    /// <param name="layer">The zero-based stamp layer.</param>
    /// <param name="x">The zero-based column.</param>
    /// <param name="y">The zero-based row.</param>
    /// <returns>The tile definition, or null for an empty cell.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the address is outside the stamp.</exception>
    public ITileDefinition? GetTile(int layer, int x, int y)
    {
        if ((uint)layer >= (uint)LayerCount)
            throw new ArgumentOutOfRangeException(nameof(layer));

        if ((uint)x >= (uint)Size.X || (uint)y >= (uint)Size.Y)
            throw new ArgumentOutOfRangeException(x < 0 || x >= Size.X ? nameof(x) : nameof(y));

        return _tiles[(layer * Size.Y + y) * Size.X + x];
    }

    /// <summary>Creates a new stamp using the specified geometric transformation.</summary>
    /// <param name="transformation">The geometric transformation to apply.</param>
    /// <returns>The transformed stamp.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the transformation is invalid.</exception>
    public TileDrawingStamp Transform(TileDrawingTransformation transformation)
    {
        if (!Enum.IsDefined(transformation))
            throw new ArgumentOutOfRangeException(nameof(transformation));

        if (!TryTransform(transformation, null, out var result))
            throw new InvalidOperationException("The stamp layout could not be transformed.");

        return result;
    }

    /// <summary>Transforms the stamp layout and optional application-defined tile properties on every layer.</summary>
    /// <param name="transformation">The geometric transformation to apply.</param>
    /// <param name="handler">The optional application-defined property transformation handler.</param>
    /// <param name="result">The complete transformed stamp, or null when rejected.</param>
    /// <returns>Whether the complete transformation succeeded.</returns>
    public bool TryTransform(TileDrawingTransformation transformation,
        ITileDrawingTransformationHandler? handler, [NotNullWhen(true)] out TileDrawingStamp? result)
    {
        result = null;

        if (!Enum.IsDefined(transformation))
            return false;

        Coordinate2 destinationSize = transformation is TileDrawingTransformation.RotateClockwise
            or TileDrawingTransformation.RotateCounterclockwise ? new Coordinate2(Size.Y, Size.X) : Size;
        var tiles = new ITileDefinition?[_tiles.Length];

        for (int layer = 0; layer < LayerCount; layer++)
        {
            for (int y = 0; y < Size.Y; y++)
            {
                for (int x = 0; x < Size.X; x++)
                {
                    if (GetTile(layer, x, y) is not { } tile)
                        continue;

                    var source = new Coordinate2(x, y);
                    var destination = transformation switch
                    {
                        TileDrawingTransformation.RotateClockwise => new Coordinate2(Size.Y - 1 - y, x),
                        TileDrawingTransformation.RotateCounterclockwise => new Coordinate2(y, Size.X - 1 - x),
                        TileDrawingTransformation.Rotate180 => new Coordinate2(Size.X - 1 - x, Size.Y - 1 - y),
                        TileDrawingTransformation.FlipHorizontal => new Coordinate2(Size.X - 1 - x, y),
                        TileDrawingTransformation.FlipVertical => new Coordinate2(x, Size.Y - 1 - y),
                        _ => throw new ArgumentOutOfRangeException(nameof(transformation))
                    };

                    if (handler != null)
                    {
                        if (!handler.TryTransformTile(tile, transformation, source, destination,
                            Size, destinationSize, out var transformed) || transformed == null)
                        {
                            return false;
                        }

                        tile = transformed;
                    }

                    tiles[(layer * destinationSize.Y + destination.Y) * destinationSize.X + destination.X] = tile;
                }
            }
        }

        result = new TileDrawingStamp(destinationSize, tiles, LayerCount);
        return true;
    }

    /// <summary>Creates a new stamp with every layer rotated 90 degrees clockwise.</summary>
    /// <returns>The rotated stamp with exchanged dimensions.</returns>
    public TileDrawingStamp RotateClockwise() => Transform(TileDrawingTransformation.RotateClockwise);

    /// <summary>Creates a new stamp with every layer rotated 90 degrees counterclockwise.</summary>
    /// <returns>The rotated stamp with exchanged dimensions.</returns>
    public TileDrawingStamp RotateCounterclockwise() => Transform(TileDrawingTransformation.RotateCounterclockwise);

    /// <summary>Creates a new stamp with every layer rotated 180 degrees.</summary>
    /// <returns>The rotated stamp with unchanged dimensions.</returns>
    public TileDrawingStamp Rotate180() => Transform(TileDrawingTransformation.Rotate180);

    /// <summary>Creates a new stamp with every layer reversed left to right.</summary>
    /// <returns>The horizontally flipped stamp.</returns>
    public TileDrawingStamp FlipHorizontal() => Transform(TileDrawingTransformation.FlipHorizontal);

    /// <summary>Creates a new stamp with every layer reversed top to bottom.</summary>
    /// <returns>The vertically flipped stamp.</returns>
    public TileDrawingStamp FlipVertical() => Transform(TileDrawingTransformation.FlipVertical);

    /// <summary>Captures an entire addressable selection without changing the map.</summary>
    /// <param name="handler">The application-owned tile map handler.</param>
    /// <param name="selection">The source rectangle and layer.</param>
    /// <param name="maximumCells">The maximum number of cells permitted in the stamp.</param>
    /// <param name="stamp">The captured stamp, or null when the selection cannot be read completely.</param>
    /// <returns>Whether every selected cell was successfully captured.</returns>
    public static bool TryCapture(ITileDrawingHandler handler, TileDrawingSelection selection,
        int maximumCells, [NotNullWhen(true)] out TileDrawingStamp? stamp)
    {
        ArgumentNullException.ThrowIfNull(handler);
        stamp = null;

        int layers = selection.AllLayers
            ? (handler as ITileDrawingMultiLayerHandler)?.LayerCount ?? 0 : 1;

        if (layers <= 0 || selection.AllLayers && layers < 2 ||
            !selection.TryGetSize(maximumCells / layers, out var size))
            return false;

        var tiles = new ITileDefinition?[size.X * size.Y * layers];

        for (int layer = 0; layer < layers; layer++)
        {
            for (int y = 0; y < size.Y; y++)
            {
                for (int x = 0; x < size.X; x++)
                {
                    var cell = new Coordinate2(selection.TopLeft.X + x, selection.TopLeft.Y + y);

                    if (!handler.TryGetTile(selection.AllLayers ? layer : selection.LayerIndex,
                        cell, out tiles[(layer * size.Y + y) * size.X + x]))
                        return false;
                }
            }
        }

        stamp = new TileDrawingStamp(size, tiles, layers);
        return true;
    }
}

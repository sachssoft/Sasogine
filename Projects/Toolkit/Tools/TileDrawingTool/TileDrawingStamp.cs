using Sachssoft.Engine.World.Tiles;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Represents an immutable rectangular snapshot of tile definitions, including empty cells.</summary>
/// <remarks>Definitions remain application-owned. Placement and runtime tile creation are handled by the drawing handler.</remarks>
public sealed class TileDrawingStamp
{
    /// <summary>The row-major tile selection captured by the stamp.</summary>
    private readonly ITileDefinition?[] _tiles;

    /// <summary>Initializes a standalone stamp from row-major tile definitions.</summary>
    /// <param name="size">The positive width and height in cells.</param>
    /// <param name="tiles">The tile definitions, including null for empty cells.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when dimensions are invalid.</exception>
    /// <exception cref="ArgumentException">Thrown when the tile count does not match the dimensions.</exception>
    public TileDrawingStamp(Coordinate2 size, IReadOnlyList<ITileDefinition?> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);

        if (size.X <= 0 || size.Y <= 0 || (long)size.X * size.Y > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(size));

        if (tiles.Count != size.X * size.Y)
            throw new ArgumentException("The tile count must match the stamp dimensions.", nameof(tiles));

        Size = size;
        _tiles = new ITileDefinition?[tiles.Count];

        for (int i = 0; i < tiles.Count; i++)
            _tiles[i] = tiles[i];
    }

    /// <summary>Gets the stamp dimensions in grid cells.</summary>
    public Coordinate2 Size
    {
        get;
    }

    /// <summary>Gets the tile at the specified local stamp coordinate.</summary>
    /// <param name="x">The zero-based column.</param>
    /// <param name="y">The zero-based row.</param>
    /// <returns>The tile definition, or null for an empty cell.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a coordinate is outside the stamp.</exception>
    public ITileDefinition? GetTile(int x, int y)
    {
        if ((uint)x >= (uint)Size.X || (uint)y >= (uint)Size.Y)
            throw new ArgumentOutOfRangeException(x < 0 || x >= Size.X ? nameof(x) : nameof(y));

        return _tiles[y * Size.X + x];
    }

    /// <summary>Creates a new stamp using the specified geometric transformation.</summary>
    /// <param name="transformation">The geometric transformation to apply.</param>
    /// <returns>The transformed stamp.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the transformation is invalid.</exception>
    public TileDrawingStamp Transform(TileDrawingTransformation transformation)
        => transformation switch
        {
            TileDrawingTransformation.RotateClockwise => RotateClockwise(),
            TileDrawingTransformation.RotateCounterclockwise => RotateCounterclockwise(),
            TileDrawingTransformation.Rotate180 => Rotate180(),
            TileDrawingTransformation.FlipHorizontal => FlipHorizontal(),
            TileDrawingTransformation.FlipVertical => FlipVertical(),
            _ => throw new ArgumentOutOfRangeException(nameof(transformation))
        };

    /// <summary>Transforms the stamp layout and optional application-defined tile properties.</summary>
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

        if (handler == null)
        {
            result = Transform(transformation);
            return true;
        }

        Coordinate2 destinationSize = transformation is TileDrawingTransformation.RotateClockwise
            or TileDrawingTransformation.RotateCounterclockwise
            ? new Coordinate2(Size.Y, Size.X) : Size;

        var tiles = new ITileDefinition?[_tiles.Length];

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
            {
                if (GetTile(x, y) is not { } tile)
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

                if (!handler.TryTransformTile(tile, transformation, source, destination,
                    Size, destinationSize, out var transformed) || transformed == null)
                {
                    return false;
                }

                tiles[destination.Y * destinationSize.X + destination.X] = transformed;
            }
        }

        result = new TileDrawingStamp(destinationSize, tiles);
        return true;
    }

    /// <summary>Creates a new stamp with the cell layout rotated 90 degrees clockwise.</summary>
    /// <returns>The rotated stamp with exchanged dimensions.</returns>
    public TileDrawingStamp RotateClockwise()
    {
        var tiles = new ITileDefinition?[_tiles.Length];

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
                tiles[x * Size.Y + Size.Y - 1 - y] = GetTile(x, y);
        }

        return new TileDrawingStamp(new Coordinate2(Size.Y, Size.X), tiles);
    }

    /// <summary>Creates a new stamp with the cell layout rotated 90 degrees counterclockwise.</summary>
    /// <returns>The rotated stamp with exchanged dimensions.</returns>
    public TileDrawingStamp RotateCounterclockwise()
    {
        var tiles = new ITileDefinition?[_tiles.Length];

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
                tiles[(Size.X - 1 - x) * Size.Y + y] = GetTile(x, y);
        }

        return new TileDrawingStamp(new Coordinate2(Size.Y, Size.X), tiles);
    }

    /// <summary>Creates a new stamp with the cell layout rotated 180 degrees.</summary>
    /// <returns>The rotated stamp with unchanged dimensions.</returns>
    public TileDrawingStamp Rotate180()
    {
        var tiles = new ITileDefinition?[_tiles.Length];

        for (int i = 0; i < _tiles.Length; i++)
            tiles[_tiles.Length - 1 - i] = _tiles[i];

        return new TileDrawingStamp(Size, tiles);
    }

    /// <summary>Creates a new stamp with the cell layout reversed left to right.</summary>
    /// <returns>The horizontally flipped stamp.</returns>
    public TileDrawingStamp FlipHorizontal()
    {
        var tiles = new ITileDefinition?[_tiles.Length];

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
                tiles[y * Size.X + Size.X - 1 - x] = GetTile(x, y);
        }

        return new TileDrawingStamp(Size, tiles);
    }

    /// <summary>Creates a new stamp with the cell layout reversed top to bottom.</summary>
    /// <returns>The vertically flipped stamp.</returns>
    public TileDrawingStamp FlipVertical()
    {
        var tiles = new ITileDefinition?[_tiles.Length];

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
                tiles[(Size.Y - 1 - y) * Size.X + x] = GetTile(x, y);
        }

        return new TileDrawingStamp(Size, tiles);
    }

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

        if (!selection.TryGetSize(maximumCells, out var size))
            return false;

        var tiles = new ITileDefinition?[size.X * size.Y];

        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                var cell = new Coordinate2(selection.TopLeft.X + x, selection.TopLeft.Y + y);

                if (!handler.TryGetTile(selection.LayerIndex, cell, out tiles[y * size.X + x]))
                    return false;
            }
        }

        stamp = new TileDrawingStamp(size, tiles);
        return true;
    }
}

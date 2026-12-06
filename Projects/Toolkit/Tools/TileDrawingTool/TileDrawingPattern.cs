using Sachssoft.Engine.World.Tiles;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Represents an immutable rectangular selection of repeating tile definitions.</summary>
/// <remarks>Empty entries leave existing cells unchanged. Tile definitions remain application-owned.</remarks>
public sealed class TileDrawingPattern
{
    /// <summary>The row-major tile selection used by the pattern.</summary>
    private readonly ITileDefinition?[] _tiles;

    /// <summary>Initializes a repeating tile pattern.</summary>
    /// <param name="size">The positive width and height in cells.</param>
    /// <param name="tiles">The row-major tile definitions, with null entries representing gaps.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the dimensions are invalid.</exception>
    /// <exception cref="ArgumentException">Thrown when the tile count does not match the dimensions.</exception>
    public TileDrawingPattern(Coordinate2 size, IReadOnlyList<ITileDefinition?> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);

        if (size.X <= 0 || size.Y <= 0 || (long)size.X * size.Y > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(size));

        if (tiles.Count != size.X * size.Y)
            throw new ArgumentException("The tile count must match the pattern dimensions.", nameof(tiles));

        Size = size;
        _tiles = new ITileDefinition?[tiles.Count];

        for (int i = 0; i < tiles.Count; i++)
            _tiles[i] = tiles[i];
    }

    /// <summary>Gets the width and height of a single pattern repetition in cells.</summary>
    public Coordinate2 Size
    {
        get;
    }

    /// <summary>Gets the tile for a world cell relative to the pattern origin, repeating in both directions.</summary>
    /// <param name="cell">The target grid coordinate.</param>
    /// <param name="origin">The grid coordinate at which the pattern begins.</param>
    /// <returns>The chosen tile definition, or null for a gap in the pattern.</returns>
    public ITileDefinition? GetTile(Coordinate2 cell, Coordinate2 origin)
    {
        int x = PositiveModulo((long)cell.X - origin.X, Size.X);
        int y = PositiveModulo((long)cell.Y - origin.Y, Size.Y);
        return _tiles[y * Size.X + x];
    }

    /// <summary>Normalizes an integer offset into a positive repeating range.</summary>
    /// <param name="value">The offset to normalize.</param>
    /// <param name="period">The positive pattern dimension.</param>
    /// <returns>The index within one repetition.</returns>
    private static int PositiveModulo(long value, int period)
    {
        int remainder = (int)(value % period);
        return remainder < 0 ? remainder + period : remainder;
    }
}

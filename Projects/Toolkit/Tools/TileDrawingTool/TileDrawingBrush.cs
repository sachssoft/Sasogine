using Sachssoft.Engine.World.Tiles;
using System;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides the current tile selection and deterministic coverage settings for drawing.
/// </summary>
public sealed class TileDrawingBrush
{
    /// <summary>The fraction of candidate cells included in a stroke.</summary>
    private float _density = 1f;

    /// <summary>
    /// Gets or sets the selected tile definition, or null when no tile is selected.
    /// </summary>
    public ITileDefinition? Tile
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the probability that a candidate grid cell is included.
    /// </summary>
    /// <value>A finite value from zero (no cells) to one (all cells).</value>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the supported range.</exception>
    public float Density
    {
        get => _density;
        set
        {
            if (!float.IsFinite(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value));

            _density = value;
        }
    }

    /// <summary>
    /// Gets or sets an optional fixed random seed. When null, the operation seed is used.
    /// </summary>
    public int? RandomSeed
    {
        get;
        set;
    }

    /// <summary>
    /// Determines whether the brush includes a candidate cell at the current density.
    /// </summary>
    /// <param name="cell">The candidate cell in grid coordinates.</param>
    /// <param name="operationSeed">The shared seed of the preview and drawing operation.</param>
    /// <returns>Whether the cell is included.</returns>
    /// <remarks>
    /// The decision is independent of traversal order and remains stable for repeated
    /// evaluations of the same coordinate, density and seed.
    /// </remarks>
    public bool IncludesCell(Coordinate2 cell, int operationSeed)
    {
        if (_density == 0f)
            return false;

        if (_density == 1f)
            return true;

        uint hash = HashCell(cell, RandomSeed ?? operationSeed);
        return (double)hash / 4294967296d < _density;
    }

    /// <summary>
    /// Combines the integer grid coordinates and seed into a uniformly mixed unsigned hash.
    /// </summary>
    /// <param name="cell">The grid cell to hash.</param>
    /// <param name="seed">The seed for the deterministic selection.</param>
    /// <returns>The mixed unsigned value.</returns>
    private static uint HashCell(Coordinate2 cell, int seed)
    {
        unchecked
        {
            uint hash = (uint)seed ^ ((uint)cell.X * 0x9E3779B1u);
            hash = (hash ^ ((uint)cell.Y * 0x85EBCA77u)) * 0xC2B2AE3Du;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            return hash ^ (hash >> 16);
        }
    }
}

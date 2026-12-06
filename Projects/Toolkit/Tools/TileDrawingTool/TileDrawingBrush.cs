using Sachssoft.Engine.World.Tiles;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides the current tile selection, footprint, and deterministic placement settings for drawing.
/// </summary>
public sealed class TileDrawingBrush
{
    /// <summary>The maximum random displacement per axis in grid cells.</summary>
    private Coordinate2 _scatter = Coordinate2.Zero;

    /// <summary>The footprint width and height in grid cells.</summary>
    private Coordinate2 _size = Coordinate2.One;

    /// <summary>The spacing of brush anchors in grid cells.</summary>
    private Coordinate2 _spacing = Coordinate2.One;

    /// <summary>The fraction of candidate cells included in a stroke.</summary>
    private float _density = 1f;

    /// <summary>The reduction in density at the edge of the brush footprint.</summary>
    private float _falloff;

    /// <summary>Gets or sets the selected tile definition, or null when no single tile is selected.</summary>
    public ITileDefinition? Tile
    {
        get;
        set;
    }

    /// <summary>Gets or sets the repeating tile pattern, which takes precedence over random or single tiles.</summary>
    public TileDrawingPattern? Pattern
    {
        get;
        set;
    }

    /// <summary>Gets or sets the equally weighted random tile alternatives used when no pattern is selected.</summary>
    public IReadOnlyList<ITileDefinition>? RandomTiles
    {
        get;
        set;
    }

    /// <summary>Gets whether the brush has a tile, a repeating pattern or random alternatives selected.</summary>
    public bool HasTileSelection => Tile != null || Pattern != null || RandomTiles is { Count: > 0 };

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
            ValidateFraction(value, nameof(value));
            _density = value;
        }
    }

    /// <summary>
    /// Gets or sets the positive rectangular brush footprint in grid cells.
    /// Even dimensions extend one additional cell to the right or bottom of the anchor.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a dimension is not positive.</exception>
    public Coordinate2 Size
    {
        get => _size;
        set
        {
            ValidatePositive(value, nameof(value));
            _size = value;
        }
    }

    /// <summary>Gets or sets the positive grid spacing between anchors, relative to the operation start.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a spacing component is not positive.</exception>
    public Coordinate2 Spacing
    {
        get => _spacing;
        set
        {
            ValidatePositive(value, nameof(value));
            _spacing = value;
        }
    }

    /// <summary>Gets or sets the maximum random cell offset on each axis.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when an offset is negative.</exception>
    public Coordinate2 Scatter
    {
        get => _scatter;
        set
        {
            if (value.X < 0 || value.Y < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            _scatter = value;
        }
    }

    /// <summary>
    /// Gets or sets the reduction in density toward the outer edge of the brush footprint.
    /// </summary>
    /// <value>A finite value from zero (uniform density) to one (zero density at the edge).</value>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the supported range.</exception>
    public float Falloff
    {
        get => _falloff;
        set
        {
            ValidateFraction(value, nameof(value));
            _falloff = value;
        }
    }

    /// <summary>Gets or sets whether to copy placements across the vertical symmetry axis.</summary>
    public bool MirrorHorizontal
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether to copy placements across the horizontal symmetry axis.</summary>
    public bool MirrorVertical
    {
        get;
        set;
    }

    /// <summary>Gets or sets the grid cell whose center defines the symmetry axes.</summary>
    public Coordinate2 MirrorCenter
    {
        get;
        set;
    }

    /// <summary>Gets or sets an optional fixed random seed, or null to use the operation seed.</summary>
    public int? RandomSeed
    {
        get;
        set;
    }

    /// <summary>
    /// Determines whether the brush includes a candidate cell at the configured base density.
    /// </summary>
    /// <param name="cell">The candidate cell in grid coordinates.</param>
    /// <param name="operationSeed">The shared seed of the preview and drawing operation.</param>
    /// <returns>Whether the cell is included.</returns>
    /// <remarks>The decision is independent of traversal order for the same coordinates, density and seed.</remarks>
    public bool IncludesCell(Coordinate2 cell, int operationSeed)
    {
        return IncludesCell(cell, RandomSeed ?? operationSeed, Density);
    }

    /// <summary>Captures a stroke's brush settings independently of later configuration changes.</summary>
    /// <returns>A brush containing the current settings and a copy of the random tile selection.</returns>
    internal TileDrawingBrush Capture()
    {
        var randomTiles = RandomTiles;

        return new TileDrawingBrush
        {
            Tile = Tile,
            Pattern = Pattern,
            RandomTiles = randomTiles == null ? null : new List<ITileDefinition>(randomTiles).AsReadOnly(),
            Density = Density,
            Size = Size,
            Spacing = Spacing,
            Scatter = Scatter,
            Falloff = Falloff,
            MirrorHorizontal = MirrorHorizontal,
            MirrorVertical = MirrorVertical,
            MirrorCenter = MirrorCenter,
            RandomSeed = RandomSeed
        };
    }

    /// <summary>Expands one shape or fill anchor into deterministic pending tile changes.</summary>
    /// <param name="anchor">The candidate grid cell supplied by the shape or fill.</param>
    /// <param name="context">The operation containing the original anchor and seed.</param>
    /// <param name="erase">Whether to generate removals rather than placements.</param>
    /// <param name="isFill">Whether the anchor belongs to a bounded fill region.</param>
    /// <returns>The changes, including null entries for rejected footprint cells counted toward the work limit.</returns>
    /// <remarks>
    /// Fill regions use a single cell per anchor without scatter or footprint falloff,
    /// so the brush does not expand beyond a searched boundary. Explicit symmetry
    /// can still copy placements to their mirrored positions.
    /// </remarks>
    internal IEnumerable<TileDrawingChange?> GetChanges(Coordinate2 anchor, TileDrawingContext context,
        bool erase, bool isFill)
    {
        if (((long)anchor.X - context.Start.X) % Spacing.X != 0 ||
            ((long)anchor.Y - context.Start.Y) % Spacing.Y != 0)
        {
            yield break;
        }

        Coordinate2 size = isFill ? Coordinate2.One : Size;
        int seed = RandomSeed ?? context.Seed;
        long left = (long)anchor.X - (size.X - 1L) / 2L;
        long top = (long)anchor.Y - (size.Y - 1L) / 2L;

        for (long y = 0; y < size.Y; y++)
        {
            for (long x = 0; x < size.X; x++)
            {
                if (!TryCreateCell(left + x, top + y, out var source))
                {
                    yield return null;
                    continue;
                }

                float density = Density;

                if (!isFill && Falloff != 0f)
                {
                    double distanceX = size.X == 1 ? 0d : Math.Abs(2d * x / (size.X - 1L) - 1d);
                    double distanceY = size.Y == 1 ? 0d : Math.Abs(2d * y / (size.Y - 1L) - 1d);
                    density *= (float)(1d - Falloff * Math.Max(distanceX, distanceY));
                }

                if (!IncludesCell(source, seed, density))
                {
                    yield return null;
                    continue;
                }

                ITileDefinition? tile = erase ? null : GetTile(source, context.Start, seed);

                if (!erase && tile == null)
                {
                    yield return null;
                    continue;
                }

                long targetX = source.X;
                long targetY = source.Y;

                if (!isFill)
                {
                    targetX += GetScatterOffset(source, seed ^ 0x19A35C7D, Scatter.X);
                    targetY += GetScatterOffset(source, seed ^ 0x6E27B10F, Scatter.Y);
                }

                if (!TryCreateCell(targetX, targetY, out var cell))
                {
                    yield return null;
                    continue;
                }

                yield return new TileDrawingChange(cell, tile);

                if (MirrorHorizontal || MirrorVertical)
                {
                    foreach (var mirrored in GetMirroredCells(cell))
                        yield return new TileDrawingChange(mirrored, tile);
                }
            }
        }
    }

    /// <summary>Enumerates additional unique, representable placements across the configured symmetry axes.</summary>
    /// <param name="cell">The original placement coordinate.</param>
    /// <returns>The mirrored grid coordinates.</returns>
    private IEnumerable<Coordinate2> GetMirroredCells(Coordinate2 cell)
    {
        long mirrorX = (long)MirrorCenter.X * 2L - cell.X;
        long mirrorY = (long)MirrorCenter.Y * 2L - cell.Y;
        bool horizontal = MirrorHorizontal && mirrorX != cell.X;
        bool vertical = MirrorVertical && mirrorY != cell.Y;

        if (horizontal && TryCreateCell(mirrorX, cell.Y, out var horizontalCell))
            yield return horizontalCell;

        if (vertical && TryCreateCell(cell.X, mirrorY, out var verticalCell))
            yield return verticalCell;

        if (horizontal && vertical && TryCreateCell(mirrorX, mirrorY, out var diagonalCell))
            yield return diagonalCell;
    }

    /// <summary>Chooses the tile at a source cell using pattern, random selection, or the single tile.</summary>
    /// <param name="cell">The unscattered source grid coordinate.</param>
    /// <param name="origin">The operation's pattern origin.</param>
    /// <param name="seed">The shared operation seed.</param>
    /// <returns>The selected definition, or null when the pattern contains a gap.</returns>
    private ITileDefinition? GetTile(Coordinate2 cell, Coordinate2 origin, int seed)
    {
        if (Pattern is { } pattern)
            return pattern.GetTile(cell, origin);

        if (RandomTiles is { Count: > 0 } alternatives)
        {
            int index = (int)(HashCell(cell, seed ^ 0x35B17AC3) % (uint)alternatives.Count);
            return alternatives[index];
        }

        return Tile;
    }

    /// <summary>Returns a stable random integer offset from negative to positive extent.</summary>
    /// <param name="cell">The source cell.</param>
    /// <param name="seed">The seed for the axis being sampled.</param>
    /// <param name="extent">The maximum offset magnitude.</param>
    /// <returns>The signed displacement in grid cells.</returns>
    private static long GetScatterOffset(Coordinate2 cell, int seed, int extent)
    {
        if (extent == 0)
            return 0L;

        return (long)(HashCell(cell, seed) % (2UL * (uint)extent + 1UL)) - extent;
    }

    /// <summary>Checks coverage using a coordinate-specific random sample and an effective density.</summary>
    /// <param name="cell">The source cell.</param>
    /// <param name="seed">The shared random seed.</param>
    /// <param name="density">The effective coverage probability.</param>
    /// <returns>Whether the cell is included.</returns>
    private static bool IncludesCell(Coordinate2 cell, int seed, float density)
    {
        if (density <= 0f)
            return false;

        if (density >= 1f)
            return true;

        return (double)HashCell(cell, seed) / 4294967296d < density;
    }

    /// <summary>Safely converts integer grid components into a representable coordinate.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <param name="cell">The resulting coordinate, or zero when it is out of range.</param>
    /// <returns>Whether both components fit into a grid coordinate.</returns>
    private static bool TryCreateCell(long x, long y, out Coordinate2 cell)
    {
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
        {
            cell = Coordinate2.Zero;
            return false;
        }

        cell = new Coordinate2((int)x, (int)y);
        return true;
    }

    /// <summary>Validates that both grid dimensions are positive.</summary>
    /// <param name="value">The grid dimensions to validate.</param>
    /// <param name="parameterName">The name of the property setter parameter.</param>
    private static void ValidatePositive(Coordinate2 value, string parameterName)
    {
        if (value.X <= 0 || value.Y <= 0)
            throw new ArgumentOutOfRangeException(parameterName);
    }

    /// <summary>Validates that a probability is finite and between zero and one.</summary>
    /// <param name="value">The probability to validate.</param>
    /// <param name="parameterName">The name of the property setter parameter.</param>
    private static void ValidateFraction(float value, string parameterName)
    {
        if (!float.IsFinite(value) || value < 0f || value > 1f)
            throw new ArgumentOutOfRangeException(parameterName);
    }

    /// <summary>Combines the integer grid coordinates and seed into a uniformly mixed unsigned hash.</summary>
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

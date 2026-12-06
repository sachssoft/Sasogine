using Sachssoft.Engine;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.World.Tiles;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Checks deterministic brush coverage, patterns, scatter and symmetry.</summary>
internal static class BrushChecks
{
    /// <summary>Runs all brush regression checks.</summary>
    public static void Run()
    {
        CheckDensity();
        CheckExpansion();
        Console.WriteLine("Brush checks passed.");
    }

    /// <summary>Checks zero and full coverage, repeatability, and approximate intermediate density.</summary>
    private static void CheckDensity()
    {
        var brush = new TileDrawingBrush { Density = 0f };
        var cells = Enumerable.Range(0, 10000).Select(i => new Coordinate2(i % 100 - 50, i / 100 - 50)).ToArray();
        Check.Require(cells.All(cell => !brush.IncludesCell(cell, 123)), "Zero density must paint nothing.");
        brush.Density = 1f;
        Check.Require(cells.All(cell => brush.IncludesCell(cell, 123)), "Full density must paint every cell.");
        brush.Density = .5f;
        var selected = cells.Where(cell => brush.IncludesCell(cell, 123)).ToArray();
        var repeated = cells.Where(cell => brush.IncludesCell(cell, 123)).ToArray();
        Check.Require(selected.SequenceEqual(repeated), "Density must be deterministic for a fixed seed.");
        Check.Require(selected.Length is > 4500 and < 5500, "Half density should approximate half the candidate cells.");
        brush.RandomSeed = 456;
        Check.Require(cells.Select(cell => brush.IncludesCell(cell, 1))
            .SequenceEqual(cells.Select(cell => brush.IncludesCell(cell, 2))), "A fixed brush seed must override the operation seed.");
    }

    /// <summary>Checks footprints, edge falloff, spacing, pattern wrapping and mirrored placement.</summary>
    private static void CheckExpansion()
    {
        var first = new TestTileDefinition("first");
        var second = new TestTileDefinition("second");
        var brush = new TileDrawingBrush { Tile = first, Size = new Coordinate2(3, 3) };
        var context = new TileDrawingContext(0, Coordinate2.Zero, Coordinate2.Zero, 7);
        Check.Require(Changes(brush, Coordinate2.Zero, context).Length == 9, "A three-by-three brush must cover nine cells.");
        brush.Falloff = 1f;
        var inner = Changes(brush, Coordinate2.Zero, context);
        Check.Require(inner.Length == 1 && inner[0].Cell == Coordinate2.Zero, "Full falloff must exclude the outer edge.");
        brush.Falloff = 0f;
        brush.Size = Coordinate2.One;
        brush.Spacing = new Coordinate2(2, 2);
        Check.Require(Changes(brush, Coordinate2.UnitX, context).Length == 0 &&
            Changes(brush, new Coordinate2(-2, 2), context).Length == 1, "Spacing must use the operation origin.");

        brush.Spacing = Coordinate2.One;
        brush.Pattern = new TileDrawingPattern(new Coordinate2(2, 2), new ITileDefinition?[] { first, second, null, first });
        Check.Require(ReferenceEquals(Changes(brush, new Coordinate2(-1, 0), context).Single().Tile, second),
            "Patterns must wrap at negative coordinates.");
        Check.Require(Changes(brush, new Coordinate2(0, 1), context).Length == 0, "Pattern gaps must leave cells unchanged.");
        brush.Pattern = null;
        brush.RandomTiles = new ITileDefinition[] { first, second };
        brush.MirrorHorizontal = true;
        brush.MirrorVertical = true;
        var mirrored = Changes(brush, new Coordinate2(2, 3), context);
        Check.Require(mirrored.Length == 4 && mirrored.Select(change => change.Cell).Distinct().Count() == 4,
            "Two symmetry axes must produce four unique placements.");
        Check.Require(mirrored.All(change => ReferenceEquals(change.Tile, mirrored[0].Tile)),
            "Mirrored cells must retain the selected random tile.");
        brush.MirrorHorizontal = false;
        brush.MirrorVertical = false;
        brush.Scatter = new Coordinate2(3, 2);
        var scattered = Changes(brush, Coordinate2.Zero, context).Single();
        var repeated = Changes(brush, Coordinate2.Zero, context).Single();
        Check.Require(scattered.Cell == repeated.Cell && ReferenceEquals(scattered.Tile, repeated.Tile),
            "Scatter and tile alternatives must be stable for the operation seed.");
        Check.Require(Math.Abs(scattered.Cell.X) <= 3 && Math.Abs(scattered.Cell.Y) <= 2, "Scatter exceeded its configured bounds.");

        brush.Size = new Coordinate2(9, 9);
        var fill = Changes(brush, Coordinate2.Zero, context, true);
        Check.Require(fill.Length == 1 && fill[0].Cell == Coordinate2.Zero, "Fill must not expand beyond its region through brush size or scatter.");
    }

    /// <summary>Returns the accepted proposals generated from a single brush anchor.</summary>
    /// <param name="brush">The configured brush.</param>
    /// <param name="anchor">The candidate anchor cell.</param>
    /// <param name="context">The operation context.</param>
    /// <param name="isFill">Whether to apply fill-specific footprint constraints.</param>
    /// <returns>The included tile changes.</returns>
    private static TileDrawingChange[] Changes(TileDrawingBrush brush, Coordinate2 anchor,
        TileDrawingContext context, bool isFill = false)
    {
        return brush.GetChanges(anchor, context, false, isFill)
            .Where(change => change.HasValue).Select(change => change.GetValueOrDefault()).ToArray();
    }
}

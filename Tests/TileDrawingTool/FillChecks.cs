using Sachssoft.Engine;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.Components.Tools.TileDrawing.Fills;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Checks finite fill regions, application-defined equivalence and search limits.</summary>
internal static class FillChecks
{
    /// <summary>Runs all fill regression checks.</summary>
    public static void Run()
    {
        var handler = new TestTileHandler(5, 5);
        var first = new TestTileDefinition("ground");
        var same = new TestTileDefinition("ground");
        handler.SetTile(Coordinate2.Zero, first);
        handler.SetTile(new Coordinate2(1, 1), same);
        handler.SetTile(new Coordinate2(4, 4), same);
        handler.SetTile(Coordinate2.Zero, first, 1);
        var context = new TileDrawingContext(0, Coordinate2.Zero, Coordinate2.Zero, 5);
        var flood = new FloodFill();

        Check.Require(flood.TryGetCells(context, handler, 25, out var direct) && direct.Count == 1,
            "Four-neighbor fill must not cross a diagonal.");
        flood.IncludeDiagonals = true;
        Check.Require(flood.TryGetCells(context, handler, 25, out var diagonal) && diagonal.Count == 2,
            "Diagonal fill must connect equivalent definitions.");
        var replacement = new ReplaceAll();
        Check.Require(replacement.TryGetCells(context, handler, 25, out var all) && all.Count == 3,
            "Replacement must find disconnected equivalent tiles in the active layer only.");
        Check.Require(!replacement.TryGetCells(context, handler, 2, out var limited) && limited.Count == 0,
            "A result exceeding the limit must not return partial changes.");
        flood.MaximumSearchCells = 1;
        Check.Require(!flood.TryGetCells(context, handler, 25, out var stopped) && stopped.Count == 0,
            "The connected search must respect its inspection limit.");

        handler = new TestTileHandler(5, 5);
        var wall = new TestTileDefinition("wall");

        foreach (var cell in handler.EnumerateCells(0))
        {
            if (cell.X == 0 || cell.Y == 0 || cell.X == 4 || cell.Y == 4)
                handler.SetTile(cell, wall);
        }

        var middle = new Coordinate2(2, 2);
        var boundary = new BoundaryFill { BoundaryTile = wall };
        context = new TileDrawingContext(0, middle, middle, 5);
        Check.Require(boundary.TryGetCells(context, handler, 25, out var enclosed) && enclosed.Count == 9,
            "Boundary fill must stop at the enclosing wall.");
        Check.Require(handler.GetTile(middle) == null, "Fill searches must not mutate the map.");
        Console.WriteLine("Fill checks passed.");
    }
}

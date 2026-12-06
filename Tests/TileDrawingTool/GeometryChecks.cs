using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;
using TileRectangle = Sachssoft.Engine.Components.Tools.TileDrawing.Shapes.Rectangle;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Checks world-to-grid mapping and deterministic raster shape geometry.</summary>
internal static class GeometryChecks
{
    /// <summary>Runs all geometry regression checks.</summary>
    public static void Run()
    {
        CheckGrid();
        CheckShapes();
        CheckExtremeCoordinates();
        Console.WriteLine("Grid and shape checks passed.");
    }

    /// <summary>Checks negative coordinates, origin, pivot and invalid positions.</summary>
    private static void CheckGrid()
    {
        var grid = new TileDrawingGrid(new Size2(16f, 8f), new Point2(4f, 8f), new Vector2(.5f));
        Check.Require(grid.TryGetCell(new Point2(4f, 8f), out var center) && center == Coordinate2.Zero,
            "The grid origin must map to the zero cell.");
        Check.Require(grid.TryGetCell(new Point2(-4f, 4f), out var boundary) && boundary == Coordinate2.Zero,
            "The top-left boundary must belong to the zero cell.");
        Check.Require(grid.TryGetCell(new Point2(-4.01f, 3.99f), out var negative) &&
            negative == new Coordinate2(-1, -1), "Negative world positions must use floor-based division.");

        Bounds2 bounds = grid.GetCellBounds(new Coordinate2(-1, -1));
        Check.Require(bounds.Left == -20f && bounds.Top == -4f && bounds.Width == 16f && bounds.Height == 8f,
            "Cell bounds must respect the normalized grid pivot.");
        Check.Require(!grid.TryGetCell(new Point2(float.NaN, 0f), out _), "Invalid positions must be rejected.");
    }

    /// <summary>Checks line continuity, inclusive rectangles, filled forms and concave polygons.</summary>
    private static void CheckShapes()
    {
        var start = new Coordinate2(-2, -1);
        var end = new Coordinate2(3, 2);
        var line = new Line();
        var forward = Cells(line, start, end);
        var reversed = Cells(line, end, start);
        Check.Require(forward.Length == 6 && forward.SequenceEqual(reversed), "Reversed lines must produce the same raster cells.");

        for (int i = 1; i < forward.Length; i++)
        {
            Check.Require(Math.Abs(forward[i].X - forward[i - 1].X) <= 1 &&
                Math.Abs(forward[i].Y - forward[i - 1].Y) <= 1, "The line contains a gap.");
        }

        var rect = new TileRectangle { IsFilled = true };
        Check.Require(Cells(rect, Coordinate2.Zero, new Coordinate2(3, 2)).Length == 12, "Filled rectangle area.");
        rect.IsFilled = false;
        Check.Require(Cells(rect, Coordinate2.Zero, new Coordinate2(3, 2)).Length == 10, "Rectangle perimeter.");

        var circle = new Circle { IsFilled = true };
        var circleCells = Cells(circle, Coordinate2.Zero, new Coordinate2(4, 2));
        Check.Require(circleCells.Length == 21 && circleCells.Contains(new Coordinate2(2, 4)), "Circle bounds must be square.");
        circle.IsFilled = false;
        var outline = Cells(circle, Coordinate2.Zero, new Coordinate2(4, 2));
        Check.Require(outline.Length == 12 && outline.All(cell => circleCells.Contains(cell)), "Circle outline must be a subset of its filled area.");

        var ellipse = new Ellipse { IsFilled = true };
        var narrow = Cells(ellipse, Coordinate2.Zero, new Coordinate2(1, 25));
        Check.Require(narrow.Any(c => c.Y == 0) && narrow.Any(c => c.Y == 25), "Narrow ellipse must retain both tips.");
        Check.Require(Cells(ellipse, start, start).Single() == start, "Degenerate ellipse must contain one cell.");

        var triangle = new Triangle { IsFilled = true };
        var triangleCells = Cells(triangle, Coordinate2.Zero, new Coordinate2(4, 4));
        Check.Require(triangleCells.Contains(new Coordinate2(2, 0)) && triangleCells.Contains(new Coordinate2(2, 3)),
            "A filled triangle must include its apex and interior.");

        var polygon = new Polygon { IsFilled = true };
        polygon.Vertices.Add(new Coordinate2(4, 0));
        polygon.Vertices.Add(new Coordinate2(4, 4));
        polygon.Vertices.Add(new Coordinate2(2, 2));
        var polygonCells = Cells(polygon, Coordinate2.Zero, new Coordinate2(0, 4));
        Check.Require(polygonCells.Contains(new Coordinate2(2, 1)) && !polygonCells.Contains(new Coordinate2(2, 4)),
            "Concave polygon filling must preserve the notch.");
    }

    /// <summary>Checks lazy bounds handling at both ends of the signed coordinate range.</summary>
    private static void CheckExtremeCoordinates()
    {
        var coordinate = new Coordinate2(int.MinValue, int.MaxValue);
        var comparer = EqualityComparer<Coordinate2>.Default;
        var set = new HashSet<Coordinate2> { coordinate };
        Check.Require(comparer.Equals(coordinate, coordinate) && coordinate.Equals((object)coordinate) &&
            !coordinate.Equals(null) && !coordinate.Equals((object)Point2.Zero),
            "Typed and object coordinate equality disagree.");
        Check.Require(set.Contains(coordinate), "Extreme coordinates did not survive hash lookup.");
        bool allFound = true;
        long allocated = GC.GetAllocatedBytesForCurrentThread();

        for (int i = 0; i < 10000; i++)
            allFound &= set.Contains(coordinate);

        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        Check.Require(allFound, "Coordinate hash lookup changed.");
        Check.Require(allocated == 0, $"Coordinate equality allocated {allocated} bytes during hash lookup.");

        var line = new Line();
        var context = new TileDrawingContext(0, new Coordinate2(int.MinValue, 0), new Coordinate2(int.MaxValue, 0), 0);
        var firstCells = line.GetCells(context).Take(4).ToArray();
        Check.Require(firstCells.Length == 4 && firstCells[0].X == int.MinValue &&
            firstCells[3].X == int.MinValue + 3, "Extreme lines must remain lazy without overflowing.");
        var rectangle = new TileRectangle { IsFilled = true };
        var corner = new Coordinate2(int.MaxValue, int.MaxValue);
        Check.Require(Cells(rectangle, corner, corner).Single() == corner, "Maximum-coordinate single-cell rectangle overflowed.");
        var grid = new TileDrawingGrid(new Size2(1));
        Check.Require(!grid.TryGetCell(new Point2(float.MaxValue, 0), out _),
            "An unrepresentable world coordinate was accepted.");
    }

    /// <summary>Returns unique cells generated by a shape and verifies the absence of duplicates.</summary>
    /// <param name="shape">The shape to rasterize.</param>
    /// <param name="start">The first corner or endpoint.</param>
    /// <param name="end">The opposite corner or endpoint.</param>
    /// <returns>The rasterized cell sequence.</returns>
    private static Coordinate2[] Cells(TileDrawingShape shape, Coordinate2 start, Coordinate2 end)
    {
        var cells = shape.GetCells(new TileDrawingContext(0, start, end, 17)).ToArray();
        Check.Require(cells.Length == cells.Distinct().Count(), "A shape returned duplicate cells.");
        return cells;
    }
}

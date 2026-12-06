using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;

/// <summary>Rasterizes geometric primitives using integer cell coordinates without rendering resources.</summary>
internal static class TileDrawingRasterizer
{
    /// <summary>Enumerates a connected Bresenham line including both endpoints.</summary>
    /// <param name="start">The first endpoint.</param>
    /// <param name="end">The final endpoint.</param>
    /// <returns>The rasterized line cells.</returns>
    internal static IEnumerable<Coordinate2> Line(Coordinate2 start, Coordinate2 end)
    {
        // Canonical endpoint order makes reversed drags produce the same cells.
        if (start.X > end.X || (start.X == end.X && start.Y > end.Y))
            (start, end) = (end, start);

        long x = start.X;
        long y = start.Y;
        long dx = Math.Abs((long)end.X - start.X);
        long dy = -Math.Abs((long)end.Y - start.Y);
        int sx = start.X < end.X ? 1 : -1;
        int sy = start.Y < end.Y ? 1 : -1;
        long error = dx + dy;

        while (true)
        {
            yield return new Coordinate2((int)x, (int)y);

            if (x == end.X && y == end.Y)
                yield break;

            long doubledError = 2L * error;

            if (doubledError >= dy)
            {
                error += dy;
                x += sx;
            }

            if (doubledError <= dx)
            {
                error += dx;
                y += sy;
            }
        }
    }

    /// <summary>Enumerates an ellipse defined by inclusive grid bounds.</summary>
    /// <param name="start">The first corner cell.</param>
    /// <param name="end">The opposite corner cell.</param>
    /// <param name="isFilled">Whether interior cells are included.</param>
    /// <returns>The rasterized ellipse cells.</returns>
    internal static IEnumerable<Coordinate2> Ellipse(Coordinate2 start, Coordinate2 end, bool isFilled)
    {
        int left = Math.Min(start.X, end.X);
        int right = Math.Max(start.X, end.X);
        int top = Math.Min(start.Y, end.Y);
        int bottom = Math.Max(start.Y, end.Y);
        double centerX = ((double)left + right) / 2d;
        double centerY = ((double)top + bottom) / 2d;
        double radiusX = ((long)right - left + 1L) / 2d;
        double radiusY = ((long)bottom - top + 1L) / 2d;

        for (long y = top; y <= bottom; y++)
        {
            var span = GetEllipseSpan(y, centerX, centerY, radiusX, radiusY, left, right);

            if (isFilled)
            {
                for (long x = span.Left; x <= span.Right; x++)
                    yield return new Coordinate2((int)x, (int)y);

                continue;
            }

            // Cells with all four axial neighbors inside are interior, not outline.
            var above = GetEllipseSpan(y - 1L, centerX, centerY, radiusX, radiusY, left, right);
            var below = GetEllipseSpan(y + 1L, centerX, centerY, radiusX, radiusY, left, right);
            long interiorLeft = Math.Max(span.Left + 1L, Math.Max(above.Left, below.Left));
            long interiorRight = Math.Min(span.Right - 1L, Math.Min(above.Right, below.Right));

            if (interiorLeft > interiorRight)
            {
                for (long x = span.Left; x <= span.Right; x++)
                    yield return new Coordinate2((int)x, (int)y);
            }
            else
            {
                for (long x = span.Left; x < interiorLeft; x++)
                    yield return new Coordinate2((int)x, (int)y);

                for (long x = interiorRight + 1L; x <= span.Right; x++)
                    yield return new Coordinate2((int)x, (int)y);
            }
        }
    }

    /// <summary>Enumerates a closed polygon outline and optionally its even-odd interior.</summary>
    /// <param name="vertices">The ordered polygon vertices.</param>
    /// <param name="isFilled">Whether to include the interior.</param>
    /// <returns>The rasterized polygon cells without duplicates.</returns>
    internal static IEnumerable<Coordinate2> Polygon(IReadOnlyList<Coordinate2> vertices, bool isFilled)
    {
        if (vertices.Count == 0)
            yield break;

        int top = vertices[0].Y;
        int bottom = top;
        var boundary = new HashSet<Coordinate2>();

        for (int i = 0; i < vertices.Count; i++)
        {
            Coordinate2 first = vertices[i];
            Coordinate2 second = vertices[(i + 1) % vertices.Count];
            top = Math.Min(top, first.Y);
            bottom = Math.Max(bottom, first.Y);

            foreach (var cell in Line(first, second))
            {
                if (boundary.Add(cell))
                    yield return cell;
            }
        }

        if (!isFilled || vertices.Count < 3)
            yield break;

        var intersections = new List<double>(vertices.Count);

        for (long y = top; y <= bottom; y++)
        {
            intersections.Clear();

            for (int i = 0; i < vertices.Count; i++)
            {
                Coordinate2 first = vertices[i];
                Coordinate2 second = vertices[(i + 1) % vertices.Count];

                if ((first.Y > y) == (second.Y > y))
                    continue;

                double x = first.X + (y - first.Y) * ((double)second.X - first.X) / ((double)second.Y - first.Y);
                intersections.Add(x);
            }

            intersections.Sort();
            long previousRight = (long)int.MinValue - 1L;

            for (int i = 0; i + 1 < intersections.Count; i += 2)
            {
                long left = Math.Max(previousRight + 1L, (long)Math.Ceiling(intersections[i]));
                long right = (long)Math.Floor(intersections[i + 1]);
                previousRight = Math.Max(previousRight, right);

                for (long x = left; x <= right; x++)
                {
                    var cell = new Coordinate2((int)x, (int)y);

                    if (!boundary.Contains(cell))
                        yield return cell;
                }
            }
        }
    }

    /// <summary>Calculates the inclusive horizontal cell span of an ellipse at a grid row.</summary>
    /// <param name="y">The grid row to sample.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    /// <param name="radiusX">The horizontal radius in cells.</param>
    /// <param name="radiusY">The vertical radius in cells.</param>
    /// <param name="left">The minimum permitted column.</param>
    /// <param name="right">The maximum permitted column.</param>
    /// <returns>An inclusive span, or an inverted range when no cells are covered.</returns>
    private static (long Left, long Right) GetEllipseSpan(long y, double centerX, double centerY,
        double radiusX, double radiusY, int left, int right)
    {
        double normalizedY = (y - centerY) / radiusY;

        if (Math.Abs(normalizedY) > 1d)
            return (long.MaxValue, long.MinValue);

        // Retain the central column(s) even at the tips of very narrow ellipses.
        double extent = Math.Max(Math.Abs(centerX - Math.Round(centerX)),
            radiusX * Math.Sqrt(Math.Max(0d, 1d - normalizedY * normalizedY)));
        return (Math.Max(left, (long)Math.Ceiling(centerX - extent)),
            Math.Min(right, (long)Math.Floor(centerX + extent)));
    }
}

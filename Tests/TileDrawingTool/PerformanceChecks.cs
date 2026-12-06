using Sachssoft.Engine;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.Components.Tools.TileDrawing.Fills;
using System.Diagnostics;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Measures bounded connected fills on increasing application-owned maps.</summary>
internal static class PerformanceChecks
{
    /// <summary>Measures time and managed allocation while verifying that the map remains untouched.</summary>
    internal static void Run()
    {
        foreach (int edge in new[] { 128, 256, 512 })
        {
            var handler = new TestTileHandler(edge, edge);
            var context = new TileDrawingContext(0, Coordinate2.Zero, Coordinate2.Zero, 123);
            var fill = new FloodFill();

            for (int warmup = 0; warmup < 2; warmup++)
                Check.Require(fill.TryGetCells(context, handler, edge * edge, out _), "Warm fill failed.");

            for (int sample = 0; sample < 3; sample++)
            {
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                bool complete = fill.TryGetCells(context, handler, edge * edge, out var cells);
                double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
                Check.Require(complete && cells.Count == edge * edge && handler.GetTile(Coordinate2.Zero) == null,
                    "The performance fixture returned partial or mutated map data.");
                Console.WriteLine(FormattableString.Invariant(
                    $"FILL PERF edge={edge} sample={sample} cells={cells.Count} elapsedMs={elapsed:F3} allocatedBytes={allocated}"));
            }
        }
    }
}

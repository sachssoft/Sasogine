using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Graphics.Brushes;
using Sachssoft.Engine.Graphics.Meshes;
using Sachssoft.Engine.Graphics.Text;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Sasogine.ShapeBatchTests;

/// <summary>Checks real GPU ordering, capacity growth and recovery across batching modes.</summary>
internal static class BatchChecks
{
    /// <summary>Renders deterministic overlap fixtures and validates their pixels and draw counts.</summary>
    /// <param name="device">The initialized graphics device.</param>
    /// <param name="camera">The camera used by the fixtures.</param>
    internal static void Run(GraphicsDevice device, TestCamera camera)
    {
        using var target = new RenderTarget2D(device, 512, 512, false, SurfaceFormat.Color, DepthFormat.None);
        using var first = new Texture2D(device, 1, 1);
        using var second = new Texture2D(device, 1, 1);
        first.SetData(new[] { Color.White });
        second.SetData(new[] { Color.White });
        using var shader = new TestShader(device);
        using var frames = new FrameBatch(device, 1);
        using var multi = new MultiFrameBatch(device, 1);
        using var tiles = new OrthogonalTileBatch(device, new Size2(64), Vector2.Zero, 1);
        using var shapes = new ShapeBatch(device);
        using var meshes = new MeshBatch(device, 1);
        using var fonts = new FontBatch(device, new FontRegistry());
        using var redMesh = CreateMesh(device, Color.Red);
        using var greenMesh = CreateMesh(device, Color.Lime);
        var transform = new QuadTransform { Position = new Point2(16), Scale = new Vector2(64) };

        foreach (var mode in Enum.GetValues<DrawBatchMode>())
        {
            Prepare(device, target);
            frames.Begin(shader, camera, first, mode);
            frames.AddFrame(transform, new PixelBounds2(0, 0, 1, 1), Color.Red, .8f);
            frames.AddFrame(transform, new PixelBounds2(0, 0, 1, 1), Color.Blue, .2f);
            frames.AddFrame(transform, new PixelBounds2(0, 0, 1, 1), Color.Lime, .2f);
            frames.End();
            ExpectPixel(device, target, mode == DrawBatchMode.FrontToBack ? Color.Red : Color.Lime, $"frames {mode}");

            Prepare(device, target);
            multi.Begin(shader, camera, mode);
            multi.AddFrame(first, transform, new PixelBounds2(0, 0, 1, 1), Color.Red, .8f);
            multi.AddFrame(second, transform, new PixelBounds2(0, 0, 1, 1), Color.Blue, .2f);
            multi.AddFrame(first, transform, new PixelBounds2(0, 0, 1, 1), Color.Lime, .2f);
            multi.End();
            Color expected = mode == DrawBatchMode.Deferred ? Color.Blue :
                mode == DrawBatchMode.FrontToBack ? Color.Red : Color.Lime;
            ExpectPixel(device, target, expected, $"multi {mode}");

            Prepare(device, target);
            tiles.Begin(shader, camera, first, mode);
            tiles.AddTile(Coordinate2.Zero, new PixelBounds2(0, 0, 1, 1), new TileTransform(Vector2.One, 0, Vector2.Zero, Vector2.Zero), null, Color.Red, .8f);
            tiles.AddTile(Coordinate2.Zero, new PixelBounds2(0, 0, 1, 1), new TileTransform(Vector2.One, 0, Vector2.Zero, Vector2.Zero), null, Color.Lime, .2f);
            tiles.End();
            ExpectPixel(device, target, mode == DrawBatchMode.FrontToBack ? Color.Red : Color.Lime, $"tiles {mode}");

            Prepare(device, target);
            shapes.Begin(shader, camera, mode);
            shapes.LayerDepth = .8f;
            shapes.AddFillRectangle(new Bounds2(16, 16, 64, 64), new SolidColorBrush(Color.Red));
            shapes.LayerDepth = .2f;
            shapes.AddFillRectangle(new Bounds2(16, 16, 64, 64), new SolidColorBrush(Color.Blue));
            shapes.AddFillRectangle(new Bounds2(16, 16, 64, 64), new SolidColorBrush(Color.Lime));
            shapes.End();
            ExpectPixel(device, target, mode == DrawBatchMode.FrontToBack ? Color.Red : Color.Lime, $"shapes {mode}");

            Prepare(device, target);
            meshes.Begin(shader, camera, first, mode);
            meshes.Add(redMesh, Matrix.Identity, .8f);
            meshes.Add(greenMesh, Matrix.Identity, .2f);
            meshes.End();
            ExpectPixel(device, target, mode == DrawBatchMode.FrontToBack ? Color.Red : Color.Lime, $"meshes {mode}");

            Prepare(device, target);
            fonts.Begin(shader, camera, mode);
            fonts.AddText("AB", "Noto Sans", 32, new TextTransform(new Point2(16)), Color.White, layerDepth: .2f);
            fonts.End();
            device.SetRenderTarget(null);
            var pixels = new Color[512 * 512];
            target.GetData(pixels);
            GeometryChecks.Check(pixels.Any(p => p.A > 0), $"font glyphs {mode}");
        }

        Prepare(device, target);
        frames.Begin(shader, camera, first);
        for (int i = 0; i < 20000; i++)
            frames.AddFrame(transform, new PixelBounds2(0, 0, 1, 1), Color.Lime);
        frames.End();
        ExpectPixel(device, target, Color.Lime, "frames 20000 capacity growth");

        Prepare(device, target);
        fonts.Begin(shader, camera);
        fonts.AddText("Recovery", "Noto Sans", 24, new TextTransform(new Point2(16)), Color.White);
        shader.FailOnApply = true;

        try
        {
            fonts.End();
            throw new InvalidOperationException("The failing shader was not invoked.");
        }
        catch (ApplicationException)
        {
            // The next Begin must succeed without recreating either nested batch.
        }

        shader.FailOnApply = false;
        fonts.Begin(shader, camera);
        fonts.AddText("Recovered", "Noto Sans", 24, new TextTransform(new Point2(16)), Color.White);
        fonts.End();
        device.SetRenderTarget(null);

        foreach (var mode in Enum.GetValues<DrawBatchMode>())
        {
            for (int warmup = 0; warmup < 2; warmup++)
            {
                Prepare(device, target);
                frames.Begin(shader, camera, first, mode);

                for (int i = 0; i < 4096; i++)
                    frames.AddFrame(transform, new PixelBounds2(0, 0, 1, 1), Color.White, i % 17);

                frames.End();
            }

            Prepare(device, target);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long draws = device.Metrics.DrawCount;
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            frames.Begin(shader, camera, first, mode);

            for (int i = 0; i < 4096; i++)
                frames.AddFrame(transform, new PixelBounds2(0, 0, 1, 1), Color.White, i % 17);

            frames.End();
            double elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            draws = device.Metrics.DrawCount - draws;
            GeometryChecks.Check(draws == (mode == DrawBatchMode.Immediate ? 4096 : 1), $"Unexpected draw count for {mode}: {draws}");
            device.SetRenderTarget(null);
            Console.WriteLine(FormattableString.Invariant($"FRAME PERF mode={mode} items=4096 elapsedMs={elapsed:F3} allocatedBytes={allocated} drawCalls={draws}"));
        }

        Console.WriteLine("Batch GPU checks passed for all four modes, shader failure recovery and 20000-frame capacity growth.");
    }

    /// <summary>Creates a tinted quad whose overlap covers the shared test pixel.</summary>
    /// <param name="device">The device that owns the mesh.</param>
    /// <param name="color">The quad tint.</param>
    /// <returns>The caller-owned mesh.</returns>
    private static Mesh<VertexPositionColorTexture> CreateMesh(GraphicsDevice device, Color color)
    {
        VertexPositionColorTexture[] vertices =
        [
            new(new Vector3(16, 16, 0), color, Vector2.Zero),
            new(new Vector3(80, 16, 0), color, Vector2.UnitX),
            new(new Vector3(80, 80, 0), color, Vector2.One),
            new(new Vector3(16, 80, 0), color, Vector2.UnitY)
        ];
        return new Mesh<VertexPositionColorTexture>(device, vertices, new short[] { 0, 1, 2, 0, 2, 3 });
    }

    /// <summary>Resets the target and the GPU states used by every fixture.</summary>
    /// <param name="device">The device to reset.</param>
    /// <param name="target">The destination surface.</param>
    private static void Prepare(GraphicsDevice device, RenderTarget2D target)
    {
        device.SetRenderTarget(target);
        device.Clear(Color.Transparent);
        device.BlendState = BlendState.AlphaBlend;
        device.DepthStencilState = DepthStencilState.None;
        device.RasterizerState = RasterizerState.CullNone;
        device.SamplerStates[0] = SamplerState.PointClamp;
    }

    /// <summary>Reads the overlap pixel after completing the GPU submission.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="target">The completed destination surface.</param>
    /// <param name="expected">Expected color of the final primitive at the overlap.</param>
    /// <param name="label">The fixture name.</param>
    private static void ExpectPixel(GraphicsDevice device, RenderTarget2D target, Color expected, string label)
    {
        device.SetRenderTarget(null);
        var pixel = new Color[1];
        target.GetData(0, new Rectangle(32, 32, 1, 1), pixel, 0, 1);
        GeometryChecks.Check(pixel[0] == expected, $"{label}: expected {expected}, observed {pixel[0]}");
    }
}

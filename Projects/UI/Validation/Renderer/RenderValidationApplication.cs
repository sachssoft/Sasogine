using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Text;
using Sachssoft.Engine.Graphics.Textures;
using Sachssoft.Engine.Input;
using Sachssoft.Engine.Scenes;
using Sachssoft.Engine.Services.Platform;

namespace Sachssoft.Engine.Controls.Examples;
/// <summary>Compares native rendering against the retained SpriteBatch path on real GPU targets.</summary>
internal sealed class RenderValidationApplication : GameApplicationBase
{
    private IFont? _font;
    private ControlSkin? _skin;
    private RenderTarget2D? _target;
    private Texture2D? _image;
    private SpriteFontAdapter? _spriteFont;
    private bool _done;
    internal static bool HalfPixelMode { get; set; }
    /// <summary>Runs the mixed-control carousel benchmark in place of the image comparison suite.</summary>
    internal static bool CarouselBenchmark { get; set; }

    internal RenderValidationApplication() : base(CreateGameConfiguration())
    {
    }

    private static GameConfiguration CreateGameConfiguration() => new()
    {
        Graphics = new GraphicsConfiguration
        {
            Width = 1160,
            Height = 760,
            SynchronizeWithVerticalRetrace = false,
            Profile = GraphicsProfile.Reach,
            PreferHalfPixelOffset = HalfPixelMode
        }
    };
    /// <inheritdoc/>
    protected override void ConfigureApplication(ApplicationConfiguration configuration)
    {
        configuration.Services.AddSingleton<ISafeAreaService>(new SafeAreaTestService());
        configuration.StartScene = static _ => new BenchmarkScene();
    }
    protected override void LoadContent()
    {
        base.LoadContent();
        if (GraphicsDevice.UseHalfPixelOffset != HalfPixelMode)
            throw new InvalidOperationException("Pixel addressing option was not applied.");
        Console.WriteLine($"HALF PIXEL: {GraphicsDevice.UseHalfPixelOffset}");
        _font = BuiltInFonts.GetFont(BuiltInFont.Sans, 20);
        _skin = ControlSkin.LoadEmbedded(GraphicsDevice);
        _target = new RenderTarget2D(GraphicsDevice, 1160, 760, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _image = new Texture2D(GraphicsDevice, 8, 8);
        var data = new Color[64];
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                data[y * 8 + x] = new Color(x * 30, y * 30, 180, 255);
        _image.SetData(data);
        var sprite = new SpriteFont(_image, new() { new(0, 0, 3, 7), new(3, 0, 3, 7), new(0, 0, 3, 7), new(0, 0, 1, 1) }, new() { new(0, 1, 3, 7), new(0, 0, 3, 7), new(0, 0, 3, 7), new(0, 0, 1, 1) }, new() { ' ', '?', 'A', 'B' }, 11, 2, new() { new(-1, 4, 1), new(1, 3, -1), new(0, 4, 1), new(0, 3, 0) }, '?');
        _spriteFont = new SpriteFontAdapter(sprite);
        Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Captures"));
    }

    private Color[] Render(Workspace root, ControlDrawContext context, string? save)
    {
        GraphicsDevice.SetRenderTarget(_target);
        GraphicsDevice.Clear(new Color(9, 14, 23));
        root.Draw(context);
        var pixels = new Color[1160 * 760];
        _target!.GetData(pixels);
        if (save is not null)
        {
            using var f = File.Create(Path.Combine(AppContext.BaseDirectory, "Captures", save + ".png"));
            _target.SaveAsPng(f, 1160, 760);
        }

        GraphicsDevice.SetRenderTarget(null);
        return pixels;
    }

    private void Compare(Workspace root, string name, float scale, Rectangle viewport)
    {
        var layout = new ControlLayoutContext(_font!);
        root.Update(new ControlInputFrame(new Size2(viewport.Width / scale, viewport.Height / scale), TimeSpan.Zero), layout);
        using var old = new ControlDrawContext(this, _font!, viewport, scale, ControlRenderer.SpriteBatch);
        using var native = new ControlDrawContext(this, _font!, viewport, scale, ControlRenderer.FrameBatch);
        Render(root, old, null);
        Render(root, native, null); // Warm glyph creation before comparison.
        var a = Render(root, old, name + "-sprite");
        var b = Render(root, native, name + "-frame");
        int differences = 0, large = 0, edges = 0, max = 0;
        for (int i = 0; i < a.Length; i++)
        {
            int error = Math.Max(Math.Max(Math.Abs(a[i].R - b[i].R), Math.Abs(a[i].G - b[i].G)), Math.Max(Math.Abs(a[i].B - b[i].B), Math.Abs(a[i].A - b[i].A)));
            if (error > 0)
                differences++;
            if (error > 2)
            {
                int x = i % 1160, y = i / 1160;
                if (Near(a, b[i], x, y) && Near(b, a[i], x, y))
                    edges++;
                else
                    large++;
            }

            max = Math.Max(max, error);
        }

        Console.WriteLine($"COMPARE {name}: changed {differences}, >2 interior {large}, edge coverage {edges}, max {max}, native calls {native.FrameDrawCalls}");
        if (large > 0 || edges > 16)
            throw new InvalidOperationException($"Rendering differs: {name}, {large} pixels.");
    }

    private static bool Near(Color[] pixels, Color expected, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int xx = x + dx, yy = y + dy;
                if (xx < 0 || xx >= 1160 || yy < 0 || yy >= 760)
                    continue;
                Color c = pixels[yy * 1160 + xx];
                if (Math.Abs(c.R - expected.R) <= 8 && Math.Abs(c.G - expected.G) <= 8 && Math.Abs(c.B - expected.B) <= 8 && Math.Abs(c.A - expected.A) <= 2)
                    return true;
            }

        return false;
    }

    /// <summary>Checks independent nearest and linear sampling in the same native workspace.</summary>
    private void CheckTextureSamplers()
    {
        using var point = new Texture2D(GraphicsDevice, 2, 1);
        using var linear = new Texture2D(GraphicsDevice, 2, 1);
        Color[] colors = [Color.Black, Color.White];
        point.SetData(colors);
        linear.SetData(colors);

        var panel = new Panel();
        panel.Add(new Image
        {
            Source = point, Width = 64, Height = 32, Stretch = StretchMode.Fill,
            HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.Start
        });
        panel.Add(new Image
        {
            Source = linear, Width = 64, Height = 32, Stretch = StretchMode.Fill,
            HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.Start,
            Margin = new Insets2(100, 0, 0, 0)
        });
        using var workspace = new Workspace(panel)
        {
            TextureSamplerSelector = texture => ReferenceEquals(texture, point) ? SamplerState.PointClamp
                : ReferenceEquals(texture, linear) ? SamplerState.LinearClamp : null
        };
        workspace.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero), new ControlLayoutContext(_font!));
        using var draw = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760));
        Color[] pixels = Render(workspace, draw, null);
        int pointValue = pixels[16 * 1160 + 31].R, linearValue = pixels[16 * 1160 + 131].R;
        if ((pointValue > 5 && pointValue < 250) || linearValue < 100 || linearValue > 155)
            throw new InvalidOperationException($"Per-texture sampling differs: point {pointValue}, linear {linearValue}.");
        Console.WriteLine($"SAMPLERS: point {pointValue}, linear {linearValue}");
    }

    /// <summary>Compares premultiplied and straight-alpha images with inherited opacity and overlapping painter order.</summary>
    private void CheckImageAlphaModes()
    {
        using var straight = new Texture2D(GraphicsDevice, 2, 1);
        using var premultiplied = new Texture2D(GraphicsDevice, 2, 1);
        straight.SetData(new[] { new Color(255, 128, 64, 128), new Color(255, 255, 255, 0) });
        premultiplied.SetData(new[] { new Color(128, 64, 32, 128), Color.Transparent });

        var panel = new Panel();
        foreach (bool useStraight in new[] { false, true })
        {
            int offset = useStraight ? 160 : 0;
            var image = new Image
            {
                Source = useStraight ? straight : premultiplied,
                AlphaMode = useStraight ? TextureAlphaMode.Straight : TextureAlphaMode.Premultiplied,
                Stretch = StretchMode.Fill, Width = 128, Height = 64,
                HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.Start,
                Margin = new Insets2(offset, 0, 0, 0), Opacity = .5f,
                Tint = new Color(128, 96, 64, 128)
            };
            panel.Add(image);
            panel.Add(new Image
            {
                Source = premultiplied, Stretch = StretchMode.Fill, Width = 64, Height = 32,
                HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.Start,
                Margin = new Insets2(offset + 16, 16, 0, 0)
            });
        }

        using var workspace = new Workspace(panel) { TextureSamplerSelector = _ => SamplerState.PointClamp };
        workspace.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero), new ControlLayoutContext(_font!));

        foreach (var renderer in new[] { ControlRenderer.FrameBatch, ControlRenderer.SpriteBatch })
        {
            using var draw = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760), 1, renderer);
            Color[] pixels = Render(workspace, draw, null);

            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                // The legacy renderer uses linear filtering. Straight and premultiplied
                // source interpolation differ across a transparent boundary, so compare
                // constant-color interiors there and every pixel in the point-sampled native path.
                if (renderer == ControlRenderer.SpriteBatch && x is >= 30 and <= 98)
                    continue;

                Color a = pixels[y * 1160 + x], b = pixels[y * 1160 + x + 160];

                if (Math.Abs(a.R - b.R) > 2 || Math.Abs(a.G - b.G) > 2 || Math.Abs(a.B - b.B) > 2 || Math.Abs(a.A - b.A) > 2)
                    throw new InvalidOperationException($"Image alpha mismatch in {renderer} at {x},{y}: {a} versus {b}.");
            }

            if (pixels[8 * 1160 + 280] != new Color(9, 14, 23))
                throw new InvalidOperationException("Transparent straight-alpha RGB leaked into the UI background.");
        }
    }

    /// <summary>Validates image outlines on both UI rendering backends.</summary>
    private void CheckImageOutlines()
    {
        using var texture = new Texture2D(GraphicsDevice, 16, 8);
        var data = new Color[128];

        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 16; x++)
                data[y * 16 + x] = Color.White;

        texture.SetData(data);

        var image = new Image
        {
            Source = texture,
            Width = 64,
            Height = 64,
            Stretch = StretchMode.Fill,
            HorizontalAlignment = LayoutAlignment.Start,
            VerticalAlignment = LayoutAlignment.Start,
            OutlineColor = Color.Black,
            OutlineThickness = 3f
        };

        using var workspace = new Workspace(image)
        {
            TextureSamplerSelector = _ => SamplerState.PointClamp
        };

        var layout = new ControlLayoutContext(_font!);
        var frame = new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero);
        Color background = new(9, 14, 23);

        foreach (var renderer in new[] { ControlRenderer.FrameBatch, ControlRenderer.SpriteBatch })
        {
            using var draw = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760), 1, renderer);

            foreach (bool atlas in new[] { false, true })
            {
                image.SourceRectangle = atlas ? new Rectangle(8, 0, 8, 8) : null;
                image.OutlineColor = Color.Black;
                image.OutlineThickness = 3f;
                workspace.Update(frame, layout);

                Color[] pixels = Render(workspace, draw, null);

                if (pixels[32 * 1160 + 32] != Color.White)
                    throw new InvalidOperationException($"Outline modified source colors: {renderer}, atlas={atlas}.");

                if (pixels[32 * 1160 + 1] != Color.Black)
                    throw new InvalidOperationException($"Outline is missing: {renderer}, atlas={atlas}.");

                if (pixels[32 * 1160 + 64] != background || pixels[64 * 1160 + 32] != background)
                    throw new InvalidOperationException($"Outline exceeded control bounds: {renderer}, atlas={atlas}.");

                image.OutlineThickness = 0f;
                workspace.Update(frame, layout);
                Color[] disabled = Render(workspace, draw, null);

                image.OutlineColor = Color.Transparent;
                image.OutlineThickness = 3f;
                workspace.Update(frame, layout);
                Color[] transparent = Render(workspace, draw, null);

                if (!disabled.AsSpan().SequenceEqual(transparent))
                    throw new InvalidOperationException($"Disabled outlines differ: {renderer}, atlas={atlas}.");

                if (disabled[32 * 1160 + 1] != Color.White)
                    throw new InvalidOperationException($"Disabled outline changed image bounds: {renderer}, atlas={atlas}.");
            }

            // Validate a registered region containing a transparent silhouette.
            using var atlasTexture = new Texture2D(GraphicsDevice, 16, 8);
            var atlasData = new Color[128];

            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    atlasData[y * 16 + x] = Color.Red;

            for (int y = 2; y < 6; y++)
                for (int x = 10; x < 14; x++)
                    atlasData[y * 16 + x] = Color.White;

            atlasTexture.SetData(atlasData);

            workspace.Registry.TextureRegions.Register($"OutlineTestRegion-{renderer}",
                new TextureRegion(atlasTexture, new PixelBounds2(8, 0, 8, 8)));

            image.Source = null;
            image.SourceRectangle = null;
            image.Region = $"OutlineTestRegion-{renderer}";
            image.OutlineColor = Color.Black;
            image.OutlineThickness = 3f;
            workspace.Update(frame, layout);

            Color[] silhouette = Render(workspace, draw, null);

            if (silhouette[32 * 1160 + 32] != Color.White)
                throw new InvalidOperationException($"Registered region source colors changed: {renderer}.");

            if (silhouette[32 * 1160 + 8] != background)
                throw new InvalidOperationException($"Transparent silhouette background changed: {renderer}.");

            if (!silhouette.Contains(Color.Black))
                throw new InvalidOperationException($"Registered region outline is missing: {renderer}.");

            if (silhouette.Contains(Color.Red))
                throw new InvalidOperationException($"Adjacent atlas region leaked: {renderer}.");

            image.Region = string.Empty;
            image.Source = texture;
            image.SourceRectangle = null;

            Console.WriteLine($"IMAGE OUTLINE ATLAS: {renderer} passed");

            Console.WriteLine($"IMAGE OUTLINE: {renderer} passed");
        }
    }

    private void AllocationProbe()
    {
        using var root = new Workspace(new TextBlock { Text = "Native cached text", Width = 200, Height = 60, Background = Color.Black.ToBrush() });
        root.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero), new ControlLayoutContext(_font!));
        using var native = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760));
        GraphicsDevice.SetRenderTarget(_target);
        for (int i = 0; i < 100; i++)
            root.Draw(native);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
            root.Draw(native);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        GraphicsDevice.SetRenderTarget(null);
        Console.WriteLine($"ALLOC: 1000 native geometry/text draws: {bytes} bytes");
        // DesktopGL's two SetData calls allocate 32 bytes each under the tested NativeAOT runtime.
        long budget = System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported ? 0 : 64000;
        if (bytes > budget)
            throw new InvalidOperationException("Native drawing exceeded its measured backend allocation budget.");
    }

    protected override void Draw(GameTime t)
    {
        if (_done || _font is null)
            return;
        _done = true;
        if (CarouselBenchmark)
        {
            CarouselStressBenchmark.Run(this, _target!, _font, _skin!);
            Exit();
            return;
        }
        CheckBrushReattachment();
        CheckImageOutlines();
        CheckBrushRendering();
        Console.WriteLine("PASS: brush reattachment and texture rendering");
        CheckWorkspaceSkins();
        CheckHostedWorkspace();
        CheckHostedSafeArea();
        CheckTextureSamplers();
        CheckImageAlphaModes();
        var view = new ControlsExampleView();
        using (var root = view.Workspace)
        {
            root.SetSkin(_skin!);
            var tabs = (TabControl)root.Content;
            for (int page = 0; page < 5; page++)
            {
                tabs.SelectedIndex = page;
                if (page == 4)
                    for (int frame = 0; frame < 180; frame++)
                        root.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.FromMilliseconds(16 + Math.Sin(frame * .15) * 4)), new ControlLayoutContext(_font));
                Compare(root, "gallery-" + page, 1, new Rectangle(0, 0, 1160, 760));
            }

            tabs.SelectedIndex = 1;
            Compare(root, "gallery-dpi", 1.25f, new Rectangle(13, 17, 1120, 720));
            var dialog = new MessageBox
            {
                Title = "Native modal",
                Message = "Overlay order, transparency and clipping",
                Buttons = MessageBoxButtons.OKCancel,
                Width = 420,
                Height = 220
            };
            _ = root.ShowDialog(dialog);
            Compare(root, "modal", 1, new Rectangle(0, 0, 1160, 760));
            dialog.Complete(DialogResult.Cancel);
            var files = new OpenFileDialog
            {
                InitialDirectory = AppContext.BaseDirectory
            };
            _ = root.ShowDialog(files);
            Compare(root, "file-dialog-sidebar", 1, new Rectangle(0, 0, 1160, 760));
            files.Complete(DialogResult.Cancel);
        }

        using (var root = new Workspace(new RendererGeometryControl(_image!, _spriteFont!, new LegacyTestFont(_font))))
        {
            Compare(root, "geometry", 1, new Rectangle(0, 0, 1160, 760));
            Compare(root, "geometry-dpi", 1.3f, new Rectangle(11, 9, 1120, 720));
        }

        using (var root = new Workspace(new RendererStressControl(_image!)))
            Compare(root, "buffer-stress", 1, new Rectangle(0, 0, 1160, 760));
        using (var root = new Workspace(new ScriptTextBox { Highlighter = new GallerySyntaxHighlighter(), Text = "-- Custom game script\nentity ball = \"player\"\nmove ball 10\n\nwait 0.5\nsay \"Ready\"", Padding = new Insets2(20) }))
        {
            root.SetSkin(_skin!);
            Compare(root, "custom-script", 1, new Rectangle(0, 0, 1160, 760));
            Compare(root, "custom-script-dpi", 1.25f, new Rectangle(13, 17, 1120, 720));
        }

        foreach (var (preset, theme) in new[]
        {
            (SkinPreset.SachssoftLight, "Light"),
            (SkinPreset.SachssoftModern, "Modern"),
            (SkinPreset.SachssoftFuturistic, "Futuristic"),
            (SkinPreset.SachssoftMedieval, "Medieval")
        })
        {
            using var themedSkin = ControlSkin.LoadEmbedded(GraphicsDevice, preset);
            var themedView = new ControlsExampleView();
            using var themedRoot = themedView.Workspace;
            themedRoot.SetSkin(themedSkin);
            themedView.ApplyPalette(themedSkin);
            var themedTabs = (TabControl)themedRoot.Content;
            themedTabs.SelectedIndex = 0;
            Compare(themedRoot, "skin-" + theme.ToLowerInvariant(), 1, new Rectangle(0, 0, 1160, 760));
            themedTabs.SelectedIndex = 4;
            Compare(themedRoot, "skin-" + theme.ToLowerInvariant() + "-tools", 1, new Rectangle(0, 0, 1160, 760));
            themedTabs.SelectedIndex = 2;
            Compare(themedRoot, "skin-" + theme.ToLowerInvariant() + "-advanced", 1, new Rectangle(0, 0, 1160, 760));
        }

        using (var root = new Workspace(new Grid { Background = new Color(30, 60, 80).ToBrush() }))
        {
            Compare(root, "opaque-full-target", 1, new Rectangle(0, 0, 1160, 760));
            Compare(root, "opaque-partial-viewport", 1, new Rectangle(13, 17, 1120, 720));
        }

        var slotTextures = new Texture2D[12];
        try
        {
            for (int i = 0; i < slotTextures.Length; i++)
            {
                var texture = slotTextures[i] = new Texture2D(GraphicsDevice, 32, 32, true, SurfaceFormat.Color);
                for (int level = 0; level < texture.LevelCount; level++)
                {
                    int edge = Math.Max(1, 32 >> level);
                    var data = new Color[edge * edge];
                    for (int n = 0; n < data.Length; n++)
                        data[n] = new Color(20 + i * 17, 30 + level * 24, 210 - i * 11, 180 + (n % 3) * 20);
                    texture.SetData(level, null, data, 0, data.Length);
                }
            }

            using var root = new Workspace(new RendererTextureSlotControl(slotTextures));
            Compare(root, "texture-slot-rollover", 1, new Rectangle(0, 0, 1160, 760));
            Compare(root, "texture-slot-rollover-dpi", 1.25f, new Rectangle(13, 17, 1120, 720));
            root.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero), new ControlLayoutContext(_font!));
            var expectedSamplers = new SamplerState[7];
            for (int slot = 1; slot < 8; slot++)
            {
                GraphicsDevice.Textures[slot] = slotTextures[slot];
                GraphicsDevice.SamplerStates[slot] = SamplerState.PointWrap;
                expectedSamplers[slot - 1] = GraphicsDevice.SamplerStates[slot];
            }

            using (var native = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760)))
                Render(root, native, null);
            for (int slot = 1; slot < 8; slot++)
                if (!ReferenceEquals(GraphicsDevice.Textures[slot], slotTextures[slot]) || !ReferenceEquals(GraphicsDevice.SamplerStates[slot], expectedSamplers[slot - 1]))
                    throw new InvalidOperationException("Texture-slot rendering changed caller sampler or texture state.");
            Console.WriteLine("PASS: twelve textures, mipmaps, slot rollover, transparency and caller texture/sampler restoration.");
        }
        finally
        {
            for (int slot = 1; slot < 8; slot++)
                GraphicsDevice.Textures[slot] = null;
            foreach (var texture in slotTextures)
                texture?.Dispose();
        }

        var changingText = new TextBlock
        {
            Text = "FPS: 40.0",
            Width = 360,
            Height = 60,
            TextHorizontalAlignment = LayoutAlignment.End,
            TextVerticalAlignment = LayoutAlignment.Center
        };
        using (var changingRoot = new Workspace(changingText))
        using (var expectedRoot = new Workspace(new TextBlock { Text = "FPS: 60.0", Width = 360, Height = 60, TextHorizontalAlignment = LayoutAlignment.End, TextVerticalAlignment = LayoutAlignment.Center }))
        using (var context = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760)))
        {
            var frame = new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero);
            var layout = new ControlLayoutContext(_font!);
            changingRoot.Update(frame, layout);
            Color[] before = Render(changingRoot, context, null);
            changingText.Text = "FPS: 60.0";
            changingRoot.Update(frame, layout);
            Color[] after = Render(changingRoot, context, null);
            expectedRoot.Update(frame, layout);
            Color[] expected = Render(expectedRoot, context, null);
            if (before.AsSpan().SequenceEqual(after) || !after.AsSpan().SequenceEqual(expected))
                throw new InvalidOperationException("Live equal-size text must render the updated glyphs at the same position.");
            Console.WriteLine("PASS: live text refresh matches a freshly laid-out control pixel for pixel.");
        }

        CheckCarouselSlide();
        SceneViewportRenderTests.Run(this, _font!);
        AllocationProbe();
        var numeric = new ValueTextBox
        {
            Minimum = 0,
            Maximum = 100,
            Step = 1,
            Value = 50,
            Width = 360,
            Height = 40,
            Margin = new Insets2(20),
            HorizontalAlignment = LayoutAlignment.Start,
            VerticalAlignment = LayoutAlignment.Start
        };
        using (var root = new Workspace(numeric))
        {
            root.SetSkin(_skin!);
            Compare(root, "value-bar", 1, new Rectangle(0, 0, 1160, 760));
            Bounds2 thumb = numeric.RangeBar.ThumbBounds;
            Vector2 pointer = new(thumb.X + thumb.Width / 2, thumb.Y + thumb.Height / 2);
            var layout = new ControlLayoutContext(_font!);
            root.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero, new[] { new ControlInputEvent(ControlInputEventType.PointerDown, pointer), new ControlInputEvent(ControlInputEventType.PointerUp, pointer) }), layout);
            if (!numeric.IsEditing)
                throw new InvalidOperationException("Click did not open numeric editing.");
            Compare(root, "value-edit", 1, new Rectangle(0, 0, 1160, 760));
            numeric.CancelEdit();
            root.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero), layout);
            root.Update(new ControlInputFrame(new Size2(1160, 760), TimeSpan.Zero, new[] { new ControlInputEvent(ControlInputEventType.PointerDown, pointer), new ControlInputEvent(ControlInputEventType.PointerMove, pointer + new Vector2(70, 0)), new ControlInputEvent(ControlInputEventType.PointerUp, pointer + new Vector2(70, 0)) }), layout);
            if (numeric.IsEditing || numeric.Value <= 50)
                throw new InvalidOperationException("Dragging must adjust the value and retain the bar.");
            Compare(root, "value-dragged", 1, new Rectangle(0, 0, 1160, 760));
        }

        Console.WriteLine("PASS: gallery, skin, clipping, DPI, transparency, sprite fonts and compatibility barriers.");
        Exit();
    }

    /// <summary>Checks that hosted input and drawing use the same offset viewport and DPI.</summary>
    private void CheckHostedWorkspace()
    {
        using var workspace = new Workspace(new Button { Content = "Hosted workspace" }) { Dpi = 192 };
        workspace.Initialize(this);
        var frame = new GameContext(this);
        var time = new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(16));
        frame.SetFrameTime(time);
        var viewport = new Rectangle(10, 20, 400, 300);
        InputSnapshot input = default;
        workspace.Update(frame, input, viewport, active: false);
        if (!workspace.Size.Equals(new Size2(200, 150)))
            throw new InvalidOperationException("The hosted workspace did not apply its DPI to the supplied viewport.");

        RenderTargetBinding[] targets = GraphicsDevice.GetRenderTargets();
        Viewport original = GraphicsDevice.Viewport;
        try
        {
            GraphicsDevice.SetRenderTarget(_target);
            Viewport targetViewport = GraphicsDevice.Viewport;
            workspace.Draw(time);
            if (!GraphicsDevice.Viewport.Equals(targetViewport))
                throw new InvalidOperationException("The hosted workspace did not restore the render target viewport.");
        }
        finally
        {
            if (targets.Length == 0)
                GraphicsDevice.SetRenderTarget(null);
            else
                GraphicsDevice.SetRenderTargets(targets);
            GraphicsDevice.Viewport = original;
        }
    }

    /// <summary>Provides deterministic native client insets for hosted GPU validation.</summary>
    private sealed class SafeAreaTestService : ISafeAreaService
    {
        /// <summary>Gets or sets the simulated native client insets.</summary>
        internal PixelInsets2 Insets { get; set; }

        /// <summary>Gets or sets whether native insets are available.</summary>
        internal bool Available { get; set; } = true;

        /// <inheritdoc/>
        public bool TryGetInsets(out PixelInsets2 insets)
        {
            insets = Insets;
            return Available;
        }
    }

    /// <summary>Validates hosted safe area layout, drawing and graphics state restoration.</summary>
    private void CheckHostedSafeArea()
    {
        var service = (SafeAreaTestService)GetService<ISafeAreaService>()!;
        var device = GraphicsDevice;
        var targets = device.GetRenderTargets();
        var originalViewport = device.Viewport;
        var originalScissor = device.ScissorRectangle;

        using var workspace = new Workspace(new Grid { Background = Color.Green.ToBrush() }) { Dpi = 192 };
        workspace.Initialize(this);

        var frame = new GameContext(this);
        var time = new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(16));
        frame.SetFrameTime(time);
        InputSnapshot input = default;

        try
        {
            device.SetRenderTarget(null);
            var viewport = device.Viewport.Bounds;
            var client = Window.ClientBounds;
            var presentation = device.PresentationParameters;
            int width = presentation.BackBufferWidth;
            int height = presentation.BackBufferHeight;

            service.Insets = new PixelInsets2(20, 30, 40, 50);

            workspace.Update(frame, input, viewport, active: false);
            if (!workspace.Size.Equals(new Size2(viewport.Width / 2f, viewport.Height / 2f)))
                throw new InvalidOperationException("Disabled safe area must preserve the viewport.");

            workspace.RespectSafeArea = true;

            var expected = Workspace.CalculateSafeAreaBounds(viewport, client, width, height, service.Insets);
            workspace.Update(frame, input, viewport, active: false);

            if (!workspace.Size.Equals(new Size2(expected.Width / 2f, expected.Height / 2f)))
                throw new InvalidOperationException("Hosted safe area must restrict the logical layout.");

            var processedSize = workspace.Size;
            var processedInsets = service.Insets;
            workspace.Dpi = 144;
            service.Insets = PixelInsets2.Zero;
            workspace.Content.Padding = new Insets2(8);
            workspace.UpdateLayout();

            if (!workspace.Size.Equals(processedSize))
                throw new InvalidOperationException("Explicit layout must preserve processed DPI and safe area.");

            workspace.Draw(time);
            workspace.Dpi = 192;
            service.Insets = processedInsets;

            var beforeDraw = device.Viewport;
            var scissor = new Rectangle(5, 5, 100, 100);
            device.ScissorRectangle = scissor;

            workspace.Draw(time);

            if (!device.Viewport.Equals(beforeDraw) || device.ScissorRectangle != scissor)
                throw new InvalidOperationException("Safe area drawing must restore viewport and scissor.");

            service.Insets = new PixelInsets2(60, 10, 20, 40);
            expected = Workspace.CalculateSafeAreaBounds(viewport, client, width, height, service.Insets);
            workspace.Update(frame, input, viewport, active: false);

            if (!workspace.Size.Equals(new Size2(expected.Width / 2f, expected.Height / 2f)))
                throw new InvalidOperationException("Changed native insets must update the hosted layout.");

            service.Available = false;
            workspace.Update(frame, input, viewport, active: false);

            if (!workspace.Size.Equals(new Size2(viewport.Width / 2f, viewport.Height / 2f)))
                throw new InvalidOperationException("Unavailable safe area must preserve the viewport.");

            service.Available = true;
            service.Insets = new PixelInsets2(client.Width, client.Height, client.Width, client.Height);
            workspace.Update(frame, input, viewport, active: false);

            if (workspace.Size.Width != 0 && workspace.Size.Height != 0)
                throw new InvalidOperationException("Fully covered safe area must have no usable layout.");

            workspace.Draw(time);

            if (!device.Viewport.Equals(beforeDraw) || device.ScissorRectangle != scissor)
                throw new InvalidOperationException("Empty safe area drawing must preserve graphics state.");

            device.SetRenderTarget(_target);
            var targetViewport = device.Viewport;
            var targetScissor = device.ScissorRectangle;

            workspace.Update(frame, input, targetViewport.Bounds, active: false);

            if (!workspace.Size.Equals(new Size2(targetViewport.Width / 2f, targetViewport.Height / 2f)))
                throw new InvalidOperationException("Offscreen layout must ignore native safe area insets.");

            workspace.Draw(time);

            if (device.RenderTargetCount != 1 ||
                !ReferenceEquals(device.GetRenderTargets()[0].RenderTarget, _target) ||
                !device.Viewport.Equals(targetViewport) || device.ScissorRectangle != targetScissor)
                throw new InvalidOperationException("Offscreen safe area drawing must preserve graphics state.");

            Console.WriteLine("PASS: Hosted safe area layout, DPI, dynamic insets, empty area and offscreen graphics state.");
        }
        finally
        {
            service.Insets = PixelInsets2.Zero;
            service.Available = true;

            if (targets.Length == 0)
                device.SetRenderTarget(null);
            else
                device.SetRenderTargets(targets);

            device.Viewport = originalViewport;
            device.ScissorRectangle = originalScissor;
        }
    }


    /// <summary>Checks automatic selection, lazy factories, caching, and ownership on a graphics device.</summary>
    /// <summary>Verifies that replacing a skin atlas retains mutable brush settings and rebinds texture sources.</summary>
    private void CheckBrushReattachment()
    {
        const string manifest = """
            <UiSkin name="BrushProbe" atlas="probe.atlas.xml">
              <Regions>
                <TextureRegion key="image" texture="default" sourceBounds="0,0,8,8"/>
              </Regions>
              <Brushes>
                <SolidColorBrush key="solid" color="#FF0000"/>
                <TextureBrush key="texture" region="{TextureRegion image}"/>
              </Brushes>
            </UiSkin>
            """;
        const string atlas = "<TextureAtlas imagePath='probe.png' width='8' height='8'/>";
        using var manifestStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(manifest));
        using var atlasStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(atlas));
        using var skin = ControlSkin.Read(manifestStream, atlasStream);
        using var replacement = new Texture2D(GraphicsDevice, 8, 8);
        var solid = (SolidColorBrush)skin.Brushes["solid"];
        solid.Color = Color.Cyan;
        solid.Opacity = .5f;
        skin.AttachTexture(_image!);
        if (!ReferenceEquals(solid, skin.Brushes["solid"]) || solid.Color != Color.Cyan || solid.Opacity != .5f)
            throw new InvalidOperationException("Initial atlas attachment discarded a mutable solid brush.");

        var texture = (TextureBrush)skin.Brushes["texture"];
        texture.Tint = Color.Orange;
        texture.Opacity = .75f;
        texture.AlphaMode = TextureAlphaMode.Straight;
        skin.AttachTexture(replacement);
        var rebound = (TextureBrush)skin.Brushes["texture"];
        if (!ReferenceEquals(solid, skin.Brushes["solid"]) || ReferenceEquals(texture, rebound) ||
            rebound.Region is not TextureRegion region || !ReferenceEquals(region.Texture, replacement) ||
            rebound.Tint != texture.Tint || rebound.Opacity != texture.Opacity || rebound.AlphaMode != texture.AlphaMode)
            throw new InvalidOperationException("Atlas replacement failed to preserve and rebind brush values.");
    }

    /// <summary>Compares existing GPU renderers for non-solid arrows, capsule bands and brush fills.</summary>
    private void CheckBrushRendering()
    {
        var brush = new TextureBrush(_image!) { Opacity = .8f };
        var controls = new Sachssoft.Engine.Controls.Layouts.StackPanel { Spacing = 16, Padding = new Insets2(20) };
        controls.Add(new ScrollBar { Orientation = Orientation.Horizontal, Width = 260, IsEnabled = false, DisabledForeground = brush });
        controls.Add(new ToggleSwitch { Background = brush, Thumb = brush, IsChecked = false });
        controls.Add(new CurveControl { Grid = brush, CurveStroke = brush });
        using var workspace = new Workspace(controls);
        workspace.SetSkin(_skin!);
        Compare(workspace, "texture-brushes", 1, new Rectangle(0, 0, 1160, 760));
    }

    private void CheckWorkspaceSkins()
    {
        using var workspace = new Workspace(new Button { Content = "Start" });
        using var borrowed = ControlSkin.LoadEmbedded(GraphicsDevice, SkinPreset.SachssoftLight);
        int factoryCalls = 0;
        workspace.RegisterSkin("Custom", device =>
        {
            factoryCalls++;
            return ControlSkin.LoadEmbedded(device, SkinPreset.SachssoftModern);
        });
        workspace.RegisterSkin("Borrowed", borrowed);
        if (workspace.AvailableSkins.Count != 7 || !workspace.ContainsSkin("Custom") || workspace.ContainsSkin("custom"))
            throw new InvalidOperationException("The workspace skin registry did not expose the expected names.");

        using var deferred = new Workspace(new Button());
        deferred.RegisterSkin("Deferred", device =>
        {
            factoryCalls++;
            return ControlSkin.LoadEmbedded(device);
        });
        deferred.SetSkin("Deferred");
        if (factoryCalls != 0 || deferred.Registry.Skin is not null)
            throw new InvalidOperationException("A pending skin selection loaded before graphics initialization.");
        deferred.InitializeGraphics(GraphicsDevice);
        if (factoryCalls != 1 || deferred.Registry.Skin?.Texture is null)
            throw new InvalidOperationException("Graphics initialization did not resolve the pending skin.");

        workspace.InitializeGraphics(GraphicsDevice);
        ControlSkin dark = workspace.Registry.Skin ?? throw new InvalidOperationException("No default workspace skin.");
        workspace.SetSkin(SkinPreset.Default);
        workspace.SetSkin("SachssoftDark");
        if (!ReferenceEquals(workspace.Registry.Skin, dark) || dark.Texture is null)
            throw new InvalidOperationException("The default and named Dark selections should share one loaded skin.");

        workspace.SetSkin("Custom");
        Texture2D owned = workspace.Registry.Skin?.Texture ?? throw new InvalidOperationException("No custom skin texture.");
        workspace.SetSkin("Borrowed");
        if (!ReferenceEquals(workspace.Registry.Skin, borrowed))
            throw new InvalidOperationException("The registered borrowed skin was not selected.");
        workspace.SetSkin("Custom");
        if (factoryCalls != 2 || !ReferenceEquals(workspace.Registry.Skin?.Texture, owned))
            throw new InvalidOperationException("Returning to a skin should reuse its texture.");
        workspace.Dispose();
        if (!owned.IsDisposed || borrowed.Texture is not { IsDisposed: false })
            throw new InvalidOperationException("The workspace disposed the wrong skin textures.");
    }

    /// <summary>Checks slide clipping and the direct scene path on the active UI target.</summary>
    private void CheckCarouselSlide()
    {
        var carousel = new Carousel
        {
            Width = 200,
            Height = 100,
            Margin = new Insets2(40, 40, 0, 0),
            Padding = Insets2.Zero,
            HorizontalAlignment = LayoutAlignment.Start,
            VerticalAlignment = LayoutAlignment.Start,
            NavigationMode = CarouselNavigationMode.None,
            ShowIndicators = false,
            Transition = CarouselTransition.Slide,
            TransitionDuration = 1
        };
        bool direct = false;
        carousel.Items.Add(new TextBlock { Background = Color.Red.ToBrush() });
        carousel.Items.Add(new SceneViewport
        {
            Background = Color.Blue.ToBrush(),
            Padding = Insets2.Zero,
            UseDirectRendering = true,
            Render = scene =>
            {
                direct = scene.Bounds == new Rectangle(140, 40, 200, 100) &&
                    scene.Clip == new Rectangle(140, 40, 100, 100) &&
                    ReferenceEquals(scene.GraphicsDevice.GetRenderTargets()[0].RenderTarget, _target);
            }
        });

        using var root = new Workspace(carousel);
        var size = new Size2(1160, 760);
        var layout = new ControlLayoutContext(_font!);
        root.Update(new ControlInputFrame(size, TimeSpan.Zero), layout);
        carousel.Next();
        root.Update(new ControlInputFrame(size, TimeSpan.FromSeconds(.5)), layout);
        using var context = new ControlDrawContext(this, _font!, new Rectangle(0, 0, 1160, 760));
        context.SetFrameTime(new GameTime(TimeSpan.FromSeconds(.5), TimeSpan.FromSeconds(.5)));
        Color[] pixels = Render(root, context, null);
        if (!direct || pixels[75 * 1160 + 90] != Color.Red || pixels[75 * 1160 + 190] != Color.Blue ||
            pixels[75 * 1160 + 20] != new Color(9, 14, 23) || pixels[75 * 1160 + 260] != new Color(9, 14, 23))
        {
            throw new InvalidOperationException("Carousel slide did not preserve the viewport clip and direct scene target.");
        }

        Console.WriteLine("PASS: Carousel slide clips both pages and keeps a translated SceneViewport on the UI target.");
    }

    protected override void UnloadContent()
    {
        _skin?.Dispose();
        _target?.Dispose();
        _image?.Dispose();
        base.UnloadContent();
    }
}

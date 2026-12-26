using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Demonstrates a scene preview driven by an editable timeline.</summary>
internal sealed class ControlsViewportPage : StackPanel
{
    /// <summary>Draws the preview geometry.</summary>
    private SpriteBatch? _batch;

    /// <summary>Provides a single white pixel for the preview geometry.</summary>
    private Texture2D? _pixel;

    /// <summary>Creates a scene viewport, render resolution selector and editable timeline.</summary>
    public ControlsViewportPage()
    {
        Padding = new Insets2(16);
        Spacing = 8;
        var timeline = new TimelineControl { Duration = 12, PixelsPerSecond = 80, SnapInterval = .25, Height = 220, Loop = true };
        var position = new TimelineTrack { Title = "Position" };
        var motion = new TimelineItem { Title = "Move right", Start = 1, Duration = 5, Background = Color.CornflowerBlue.ToBrush() };
        position.Items.Add(motion);
        timeline.Tracks.Add(position);
        var appearance = new TimelineTrack { Title = "Appearance" };
        appearance.Items.Add(new TimelineItem { Title = "Highlight", Start = 3, Duration = 3, Background = Color.SeaGreen.ToBrush(), IsLocked = true });
        timeline.Tracks.Add(appearance);
        var viewport = new SceneViewport { Height = 210, Padding = Insets2.Zero, ClearColor = new Color(20, 29, 42) };
        viewport.Render = context => DrawPreview(context, (float)Math.Clamp((timeline.Time - motion.Start) / motion.Duration, 0, 1));
        Add(viewport);

        var toolbar = new WrapPanel { Spacing = 12 };
        var play = new Button { Content = "Play / pause", Width = 150, Height = 32 };
        play.Clicked += (_, _) => timeline.IsPlaying = !timeline.IsPlaying;
        toolbar.Add(play);
        var reset = new Button { Content = "Reset time", Width = 130, Height = 32 };
        reset.Clicked += (_, _) => timeline.Time = 0;
        toolbar.Add(reset);
        var scale = new Slider { Minimum = .25f, Maximum = 1, Value = 1, Width = 180, Height = 32 };
        var status = new TextBlock { Text = "Render scale: 100%", Height = 32 };
        scale.ValueChanged += (_, _) =>
        {
            viewport.RenderScale = (float)scale.Value;
            status.Text = $"Render scale: {scale.Value:P0}";
        };
        toolbar.Add(scale);
        toolbar.Add(status);
        Add(toolbar);
        Add(timeline);
        Add(new TextBlock { Text = "Drag the blue block or resize its edges. Drag the ruler to seek. Ctrl+wheel zooms.", WrapText = true });
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _batch?.Dispose();
        _pixel?.Dispose();
        _batch = null;
        _pixel = null;
        base.OnDetached();
    }

    /// <summary>Draws a moving marker into the viewport-owned offscreen target.</summary>
    /// <param name="context">The current scene rendering pass.</param>
    /// <param name="progress">The normalized position of the moving marker.</param>
    private void DrawPreview(SceneViewportDrawContext context, float progress)
    {
        if (_batch is null || _pixel is null)
        {
            _batch = new SpriteBatch(context.GraphicsDevice);
            _pixel = new Texture2D(context.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }

        Rectangle bounds = context.Bounds;
        int size = Math.Max(1, Math.Min(bounds.Width, bounds.Height) / 5);
        int x = bounds.X + (int)((bounds.Width - size) * progress);
        int y = bounds.Y + (bounds.Height - size) / 2;
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_pixel, new Rectangle(bounds.X, y + size / 2, bounds.Width, 2), Color.DimGray);
        _batch.Draw(_pixel, new Rectangle(x, y, size, size), Color.CornflowerBlue);
        _batch.End();
    }
}

using System;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Controls.Drawing;
namespace Sachssoft.Engine.Controls;

public partial class SceneViewport
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "Image";

    /// <summary>
    /// Gets or sets the callback that draws the scene.
    /// </summary>
    public  Action<SceneViewportDrawContext>? Render
    {
        get => _render;
        set
        {
            if (SetNotify(ref _render, value, RenderArgs)) _targetReady = false;
        }
    }

    /// <summary>
    /// Gets or sets the borrowed fallback texture, stretched to the content area.
    /// </summary>
    public Texture2D? Source { get => _source; set => SetNotify(ref _source, value, SourceArgs); }

    /// <summary>
    /// Gets or sets whether drawing invokes Render instead of sampling Source.
    /// </summary>
    public  bool UseDirectRendering
    {
        get => _useDirectRendering;
        set => SetNotify(ref _useDirectRendering, value, DirectArgs);
    }

    /// <summary>
    /// Gets or sets the uniform opaque UI backdrop used to reproduce premultiplied image compositing.
    /// </summary>
    /// <remarks>Null keeps the scene's direct color output. A supplied color must match the underlying UI.</remarks>
    public  Color? CompositeBackground
    {
        get => _compositeBackground;
        set => SetNotify(ref _compositeBackground, value, CompositeArgs);
    }

    /// <summary>Gets or sets the positive render resolution multiplier. The default is one.</summary>
    public float RenderScale
    {
        get => _renderScale;
        set
        {
            if (!float.IsFinite(value) || value <= 0 || value > 1)
                throw new ArgumentOutOfRangeException(nameof(value), "Render scale must be greater than zero and at most one.");
            SetNotify(ref _renderScale, value, RenderScaleArgs);
        }
    }

    /// <summary>Gets or sets the requested offscreen multisample count. Zero disables multisampling.</summary>
    public int MultiSampleCount
    {
        get => _multiSampleCount;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            if (SetNotify(ref _multiSampleCount, value, SamplesArgs)) _targetReady = false;
        }
    }

    /// <summary>Gets or sets the color used to clear the owned render target.</summary>
    public Color ClearColor
    {
        get => _clearColor;
        set => SetNotify(ref _clearColor, value, ClearColorArgs);
    }

    /// <summary>Gets the displayed content bounds in physical window pixels.</summary>
    public Rectangle ScreenBounds
    {
        get
        {
            Bounds2 bounds = ControlTransforms.TransformBounds(ContentBounds, ControlTransforms.GetVisualTransform(this));
            float scale = Workspace?.FrameScale ?? 1;
            Point origin = Workspace?.FrameOrigin ?? Point.Zero;
            int left = (int)Math.Floor(origin.X + bounds.Left * scale);
            int top = (int)Math.Floor(origin.Y + bounds.Top * scale);
            int right = (int)Math.Ceiling(origin.X + bounds.Right * scale);
            int bottom = (int)Math.Ceiling(origin.Y + bounds.Bottom * scale);
            return new Rectangle(left, top, bounds.Width > 0 ? right - left : 0, bounds.Height > 0 ? bottom - top : 0);
        }
    }

    /// <summary>Gets the planned scene resolution in pixels using the last processed workspace layout.</summary>
    public PixelSize2 RenderSize => Source is { } source && !UseDirectRendering
        ? new PixelSize2(source.Width, source.Height)
        : GetRenderSize(Workspace?.FrameScale ?? 1, UseDirectRendering ? 1 : RenderScale);

    internal RenderTargetColorSource? ColorSource => _colorSource;

    private bool HasCurrentTarget => _targetReady && !UseDirectRendering && Source is null && Render is not null &&
        _target is { IsDisposed: false } target && _targetSamples == MultiSampleCount &&
        RenderSize.Equals(new PixelSize2(target.Width, target.Height));
}

using System;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Controls.Drawing;
namespace Sachssoft.Engine.Controls;
/// <summary>
/// Renders a scene into a reusable target inside a UI layout slot.
/// </summary>
/// <remarks>Textures assigned to <see cref="Source"/> remain caller-owned.</remarks>
public partial class SceneViewport : Control, IColorPickSource
{
    /// <summary>Identifies changes to ClearColor.</summary>
    private static readonly PropertyChangedEventArgs ClearColorArgs = new(nameof(ClearColor));

    /// <summary>Identifies changes to CompositeBackground.</summary>
    private static readonly PropertyChangedEventArgs CompositeArgs = new(nameof(CompositeBackground));

    /// <summary>Identifies changes to UseDirectRendering.</summary>
    private static readonly PropertyChangedEventArgs DirectArgs = new(nameof(UseDirectRendering));

    /// <summary>Identifies changes to Render.</summary>
    private static readonly PropertyChangedEventArgs RenderArgs = new(nameof(Render));

    /// <summary>Identifies changes to RenderScale.</summary>
    private static readonly PropertyChangedEventArgs RenderScaleArgs = new(nameof(RenderScale));

    /// <summary>Identifies changes to MultiSampleCount.</summary>
    private static readonly PropertyChangedEventArgs SamplesArgs = new(nameof(MultiSampleCount));

    /// <summary>Identifies changes to Source.</summary>
    private static readonly PropertyChangedEventArgs SourceArgs = new(nameof(Source));

    /// <summary>Stores render.</summary>
    private Action<SceneViewportDrawContext>? _render;

    /// <summary>Stores clear color.</summary>
    private Color _clearColor = Color.Transparent;

    /// <summary>Stores composite background.</summary>
    private Color? _compositeBackground;

    /// <summary>Stores target.</summary>
    private RenderTarget2D? _target;

    /// <summary>Stores color source.</summary>
    private RenderTargetColorSource? _colorSource;

    /// <summary>Stores source.</summary>
    private Texture2D? _source;

    /// <summary>Stores target ready.</summary>
    private bool _targetReady;

    /// <summary>Stores use direct rendering.</summary>
    private bool _useDirectRendering;

    /// <summary>Stores render scale.</summary>
    private float _renderScale = 1;

    /// <summary>Stores multi sample count.</summary>
    private int _multiSampleCount;

    /// <summary>Stores target samples.</summary>
    private int _targetSamples;

    /// <summary>Maps a physical window position to a pixel in the displayed scene.</summary>
    /// <param name="screenPosition">The physical window position.</param>
    /// <param name="pixel">The corresponding scene pixel.</param>
    /// <returns>Whether the point lies in the visible scene.</returns>
    public bool TryGetRenderPosition(Point screenPosition, out Point pixel)
    {
        Point origin = Workspace?.FrameOrigin ?? Point.Zero;
        float scale = Workspace?.FrameScale ?? 1;
        return TryMap(new Vector2((screenPosition.X - origin.X) / scale, (screenPosition.Y - origin.Y) / scale),
            RenderSize, out pixel);
    }

    /// <inheritdoc/>
    public bool TryPick(Vector2 position, out Color color)
    {
        color = default;
        if (!HasCurrentTarget || !TryMap(position, RenderSize, out Point pixel) || _target is not { } target)
            return false;
        _colorSource ??= new RenderTargetColorSource(target, new Bounds2(0, 0, target.Width, target.Height));
        return _colorSource.TryPick(new Vector2(pixel.X + .5f, pixel.Y + .5f), out color);
    }

    internal bool IsWaitingForColor(Vector2 position) =>
        !UseDirectRendering && Source is null && Render is not null && !HasCurrentTarget && TryMap(position, RenderSize, out _);

    private bool TryMap(Vector2 position, PixelSize2 size, out Point pixel)
    {
        pixel = default;
        if (size.Width <= 0 || size.Height <= 0 || Workspace is not { } workspace ||
            !new Bounds2(0, 0, workspace.Size.Width, workspace.Size.Height).Contains(position.X, position.Y))
            return false;

        Vector2 local = ControlTransforms.ToLayout(this, position);
        Bounds2 content = ContentBounds;
        if (!content.Contains(local.X, local.Y))
            return false;
        for (Control? node = this, child = null; node is not null; child = node, node = node.Parent)
        {
            if (!node.IsVisible || node.Opacity <= 0) return false;
            Vector2 point = ControlTransforms.ToLayout(node, position);
            if (!node.Bounds.Contains(point.X, point.Y) ||
                child is not null && !node.GetChildClip(child).Contains(point.X, point.Y))
                return false;
        }
        pixel = new Point(Math.Min(size.Width - 1, (int)((local.X - content.X) / content.Width * size.Width)),
            Math.Min(size.Height - 1, (int)((local.Y - content.Y) / content.Height * size.Height)));
        return true;
    }

    private PixelSize2 GetRenderSize(float dpi, float scale)
    {
        Bounds2 bounds = ContentBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return PixelSize2.Zero;
        return new PixelSize2(Math.Max(1, checked((int)(Math.Ceiling(bounds.Width * dpi) * scale))),
            Math.Max(1, checked((int)(Math.Ceiling(bounds.Height * dpi) * scale))));
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
        => Source is { } source ? new Size2(source.Width, source.Height) : Size2.Zero;

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        Bounds2 content = new(Padding.Left, Padding.Top, ContentBounds.Width, ContentBounds.Height);
        using (context.PushClipScope(content))
        {
            if (UseDirectRendering && Render is { } render) context.DrawScene(content, render, CompositeBackground);
            else if (Source is { } source) context.DrawTexture(source, source.Bounds, content, Color.White);
            else if (Render is { } draw)
            {
                PixelSize2 size = GetRenderSize(context.Scale, RenderScale);
                if (size.Width <= 0 || size.Height <= 0) return;
                var device = context.GraphicsDevice;
                if (_target is not { IsDisposed: false } target || !ReferenceEquals(target.GraphicsDevice, device) ||
                    target.Width != size.Width || target.Height != size.Height || _targetSamples != MultiSampleCount)
                {
                    ReleaseTarget();
                    _target = new RenderTarget2D(device, size.Width, size.Height, false, SurfaceFormat.Color,
                        DepthFormat.Depth24, MultiSampleCount, RenderTargetUsage.PreserveContents);
                    _targetSamples = MultiSampleCount;
                }
                _targetReady = false;
                context.DrawSceneToTarget(_target!, draw, ClearColor);
                _targetReady = true;
                context.DrawTexture(_target!, _target!.Bounds, content, Color.White);
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        ReleaseTarget();
        base.OnDetached();
    }

    private void ReleaseTarget()
    {
        _target?.Dispose();
        _target = null;
        _colorSource = null;
        _targetReady = false;
    }
}

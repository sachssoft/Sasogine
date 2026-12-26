using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Graphics.Textures;
using System;

namespace Sachssoft.Engine.Controls.Drawing;
/// <summary>
/// Draws a UI tree through a native frame batch with local coordinates and nested clipping.
/// </summary>
/// <remarks>
/// The context owns both rendering paths and their graphics resources. The caller owns fonts.
/// Native fonts and built-in geometry use the frame batch. Legacy fonts and custom SpriteBatch
/// access create explicit ordering barriers. Custom controls must not begin/end batches or change device state.
/// Colors use premultiplied alpha. Coordinates support translation and uniform DPI scaling.
/// </remarks>
public sealed class ControlDrawContext : GameContext, IDisposable, IFrameBatch
{
    /// <summary>Composites straight-alpha legacy sprites into the premultiplied UI target.</summary>
    private readonly BlendState _straightAlphaBlend = ControlAlpha.CreateStraightBlend();

    private readonly SamplerState[] _sceneSamplers = new SamplerState[8];
    private readonly Texture?[] _sceneTextures = new Texture?[8];
    private RenderTargetBinding[] _sceneTargets = Array.Empty<RenderTargetBinding>();
    private RenderTargetBinding[] _sceneCurrentTargets = Array.Empty<RenderTargetBinding>();
    private readonly RasterizerState _sceneRasterizer = new() { CullMode = CullMode.None, ScissorTestEnable = true };
    private bool _drawingScene;
    internal Sachssoft.Engine.Scenes.SceneDrawContext? SceneContext { get; set; }
    /// <summary>Retains a reusable scene texture for affine composition.</summary>
    private RenderTarget2D? _transformedSceneTarget;
    private SpriteBatch? _sceneCompositeBatch;
    private readonly BlendState _sceneCompositeBlend = new()
    {
        ColorSourceBlend = Blend.InverseDestinationAlpha, ColorDestinationBlend = Blend.One,
        AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.Zero
    };
    private SpriteBatch? _batch;
    private readonly ControlFrameBatch? _frameBatch;
    private readonly Texture2D _white;
    private readonly RasterizerState _rasterizer;
    private bool _active, _batchActive, _disposed, _legacyControl;

    /// <summary>Identifies the representation used by the currently active compatibility batch.</summary>
    private TextureAlphaMode _legacyAlphaMode;

    /// <summary>Stores the source alpha representation during texture region submission.</summary>
    private TextureAlphaMode _regionAlphaMode = TextureAlphaMode.Premultiplied;

    /// <summary>Identifies the sampler used by the currently active compatibility batch.</summary>
    private SamplerState? _legacySampler;

    /// <summary>Resolves optional texture-specific sampler states.</summary>
    private Func<Texture2D, SamplerState?>? _textureSamplerSelector;
    private Rectangle _viewport;
    private float _scale;
    private float _opacity = 1;

    /// <summary>Maps absolute layout coordinates through the current control's visual ancestors.</summary>
    private Matrix _visualTransform = Matrix.Identity;
    private Bounds2 _currentBounds, _currentClip;
    /// <summary>Retains reusable inward halfplanes for rotated ancestor clips.</summary>
    private Vector3[] _clipPlanes = new Vector3[32];
    /// <summary>Tracks the active prefix shared with the frame batch.</summary>
    private int _clipPlaneCount;
    private UIRegistry? _registry;
    private Viewport _previousViewport;
    private Rectangle _previousScissor;
    private BlendState? _previousBlend;
    private DepthStencilState? _previousDepth;
    private RasterizerState? _previousRasterizer;
    private SamplerState? _previousSampler;
    private readonly bool _usesWorkspaceFont;

    /// <summary>Creates persistent UI drawing resources using the built-in default font.</summary>
    /// <param name="application">The application that owns the graphics device.</param>
    /// <param name="viewport">The drawing viewport in pixels.</param>
    /// <param name="scale">The physical pixels per logical unit.</param>
    public ControlDrawContext(GameApplicationBase application, Rectangle viewport, float scale = 1)
        : this(application, ControlLayoutContext.Default.DefaultFont, viewport, scale, useWorkspaceFont: true)
    {
    }

    internal ControlDrawContext(GameApplicationBase application, IFont defaultFont, Rectangle viewport, float scale, bool useWorkspaceFont)
        : this(application, defaultFont, viewport, scale)
    {
        _usesWorkspaceFont = useWorkspaceFont;
    }

    /// <summary>
    /// Creates persistent UI drawing resources for the application graphics device.
    /// </summary>
    public ControlDrawContext(GameApplicationBase application, IFont defaultFont, Rectangle viewport, float scale = 1) : this(application, defaultFont, viewport, scale, ControlRenderer.FrameBatch)
    {
    }

    /// <summary>
    /// Creates a context with an explicit renderer for compatibility or controlled comparison.
    /// </summary>
    public ControlDrawContext(GameApplicationBase application, IFont defaultFont, Rectangle viewport, float scale, ControlRenderer renderer) : base(application)
    {
        if (renderer is not (ControlRenderer.FrameBatch or ControlRenderer.SpriteBatch))
            throw new ArgumentOutOfRangeException(nameof(renderer));
        Renderer = renderer;
        DefaultFont = defaultFont ?? throw new ArgumentNullException(nameof(defaultFont));
        SetViewport(viewport, scale);
        if (renderer == ControlRenderer.FrameBatch)
            _frameBatch = new ControlFrameBatch(GraphicsDevice);
        else
            _batch = new SpriteBatch(GraphicsDevice);
        _white = new Texture2D(GraphicsDevice, 1, 1);
        _white.SetData(new[] { Color.White });
        if (_frameBatch is not null) _frameBatch.OpaqueWhiteTexture = _white;
        _rasterizer = new RasterizerState
        {
            CullMode = CullMode.None,
            ScissorTestEnable = true
        };
    }

    /// <summary>
    /// Gets the selected renderer.
    /// </summary>
    public ControlRenderer Renderer { get; }

    /// <summary>
    /// Gets native draw calls from the current or most recently completed frame.
    /// </summary>
    public int FrameDrawCalls => _frameBatch?.DrawCalls ?? 0;

    /// <summary>
    /// Gets the active native batch. Access ends an active compatibility SpriteBatch.
    /// </summary>
    public ControlFrameBatch FrameBatch
    {
        get
        {
            EnsureDrawing();
            if (_frameBatch is null)
                throw new InvalidOperationException("This context uses the legacy renderer.");
            EndLegacy();
            _legacyControl = false;
            return _frameBatch;
        }
    }

    /// <summary>
    /// Gets the default caller-owned font, matching the layout context.
    /// </summary>
    public IFont DefaultFont { get; private set; }

    internal void UseLayoutFont(IFont font)
    {
        if (_usesWorkspaceFont)
            DefaultFont = font;
    }
    /// <summary>
    /// Gets the logical viewport size.
    /// </summary>
    public Size2 LogicalSize => new(_viewport.Width / _scale, _viewport.Height / _scale);
    /// <summary>
    /// Gets the physical viewport used for drawing.
    /// </summary>
    public Rectangle Viewport => _viewport;
    /// <summary>
    /// Gets physical pixels per logical UI unit.
    /// </summary>
    public float Scale => _scale;

    /// <summary>
    /// Gets the compatibility batch, flushing native work first. Prefer FrameBatch for new custom drawing.
    /// </summary>
    public SpriteBatch SpriteBatch
    {
        get
        {
            EnsureDrawing();
            _legacyControl = true;
            EnsureLegacy();
            return _batch!;
        }
    }

    /// <summary>
    /// Gets the composed opacity for custom drawing.
    /// </summary>
    public float Opacity => _opacity;

    /// <summary>Applies workspace-owned sampler selection to the native batch, when present.</summary>
    /// <param name="selector">The optional per-texture sampler resolver.</param>
    internal void SetTextureSamplerSelector(Func<Texture2D, SamplerState?>? selector)
    {
        _textureSamplerSelector = selector;

        if (_frameBatch is not null)
            _frameBatch.TextureSamplerSelector = selector;
    }

    internal void Bind(UIRegistry registry) => _registry = registry;
    /// <summary>
    /// Draws an explicitly resolved skin part; false permits a procedural fallback.
    /// </summary>
    public bool DrawSkinPart(Control control, string part, Bounds2 bounds, string state = "Normal", Color? tint = null)
    {
        if (_registry?.Skin is not ControlSkin skin || !skin.FindResource(control, part, state, _registry.Styles, out var resource))
            return false;
        string? standardStyle = control.StandardStyleName;
        bool isBackground = part == "Background" || (control is TabItem && part == "Content");
        if (isBackground && control.BorderThickness > 0 && (control.IsStyleLocal("Border") || standardStyle is not null && _registry.SkinBrushes.TryGetValue(standardStyle, out var borderBrushes) && borderBrushes.TryGetValue("Border", out Brush? borderBaseline) && !control.Border.VisualEquals(borderBaseline)))
            return false;
        if (isBackground || part == "Focus")
        {
            string key = part == "Focus" ? "FocusedBorder" : state.Contains("Disabled", StringComparison.Ordinal) ? "DisabledBackground" : state.Contains("Pressed", StringComparison.Ordinal) ? "PressedBackground" : state.Contains("Hover", StringComparison.Ordinal) ? "HoverBackground" : "Background";
            Brush current = key switch
            {
                "FocusedBorder" => control.FocusedBorder,
                "DisabledBackground" => control.DisabledBackground,
                "PressedBackground" => control.PressedBackground,
                "HoverBackground" => control.HoverBackground,
                _ => control.Background
            };
            if (control.IsStyleLocal(key) || standardStyle is not null && _registry.SkinBrushes.TryGetValue(standardStyle, out var brushes) && brushes.TryGetValue(key, out Brush? baseline) && !current.VisualEquals(baseline))
                return false;
        }

        return resource.IsBrush ? DrawSkinBrush(resource.Key, bounds, tint) : DrawSkinRegion(resource.Key, bounds, tint);
    }

    /// <summary>
    /// Draws a named texture region from the UI registry, including local registrations and the active skin.
    /// </summary>
    /// <param name="name">The registered region name.</param>
    /// <param name="bounds">The destination in local coordinates.</param>
    /// <param name="tint">The optional premultiplied tint.</param>
    /// <returns>Whether the region was resolved and submitted.</returns>
    public bool DrawSkinRegion(string name, Bounds2 bounds, Color? tint = null)
    {
        if (_registry is null || !_registry.TextureRegions.TryGet(name, out ITextureRegion? region))
            return false;

        DrawTextureRegion(region, bounds, tint ?? Color.White);
        return true;
    }

    /// <summary>Draws a named brush from the UI registry, including local registrations and the active skin.</summary>
    /// <param name="name">The registered brush name.</param>
    /// <param name="bounds">The destination in local coordinates.</param>
    /// <param name="tint">An optional premultiplied modulation color for built-in brushes.</param>
    /// <returns>Whether the brush was resolved.</returns>
    /// <remarks>Custom brushes define their own drawing behavior and receive no additional tint.</remarks>
    public bool DrawSkinBrush(string name, Bounds2 bounds, Color? tint = null)
    {
        if (_registry is null || !_registry.Brushes.TryGet(name, out Brush? brush))
            return false;

        EnsureDrawing();

        if (brush.Opacity == 0f || bounds.Width <= 0f || bounds.Height <= 0f)
            return true;

        if (tint is Color modulation && modulation != Color.White)
        {
            if (brush is SolidColorBrush solid)
            {
                FillRectangle(bounds, MultiplyTint(solid.Color, modulation) * solid.Opacity);
                return true;
            }

            if (brush is TextureBrush texture)
            {
                DrawTextureRegion(texture.Region, bounds, MultiplyTint(texture.Tint, modulation) * texture.Opacity, texture.AlphaMode);
                return true;
            }
        }

        FillRectangle(bounds, brush);
        return true;
    }

    /// <summary>
    /// Draws an explicit orientation or shared style part.
    /// </summary>
    public bool DrawSkinStylePart(string style, string part, Bounds2 bounds, string state = "Normal", Color? tint = null)
    {
        if (_registry?.Skin is not ControlSkin skin || !skin.FindStyleResource(style, part, state, _registry.Styles, out var resource))
            return false;
        return resource.IsBrush ? DrawSkinBrush(resource.Key, bounds, tint) : DrawSkinRegion(resource.Key, bounds, tint);
    }

    /// <summary>Multiplies two premultiplied color tints channel by channel.</summary>
    /// <param name="left">The brush color.</param>
    /// <param name="right">The additional tint.</param>
    /// <returns>The modulated premultiplied color.</returns>
    private static Color MultiplyTint(Color left, Color right) => new(
        (left.R * right.R + 127) / 255, (left.G * right.G + 127) / 255,
        (left.B * right.B + 127) / 255, (left.A * right.A + 127) / 255);

    /// <summary>
    /// Temporarily clips local drawing, restoring the previous nested clip on disposal.
    /// </summary>
    public IDisposable PushClip(Bounds2 localBounds) => PushClipScope(localBounds);
    /// <summary>
    /// Creates an allocation-free local clip scope. Dispose in reverse nesting order without copying it.
    /// </summary>
    public ControlClipScope PushClipScope(Bounds2 localBounds)
    {
        EnsureDrawing();
        Bounds2 previous = _currentClip;
        int previousPlanes = _clipPlaneCount;
        var absolute = new Bounds2(_currentBounds.X + localBounds.X, _currentBounds.Y + localBounds.Y, localBounds.Width, localBounds.Height);
        PushVisualClip(absolute, _visualTransform);
        SetControl(_currentBounds, Control.Intersect(previous, ControlTransforms.TransformBounds(absolute, _visualTransform)), _opacity, true, _visualTransform);
        return new ControlClipScope(this, previous, previousPlanes);
    }

    /// <summary>Adds exact inward clip planes only when an axis-aligned envelope cannot describe the rectangle.</summary>
    /// <param name="bounds">The absolute layout rectangle.</param>
    /// <param name="transform">The visual transform mapping the rectangle to workspace coordinates.</param>
    /// <returns>The plane count to restore after the nested drawing operation.</returns>
    internal int PushVisualClip(Bounds2 bounds, Matrix transform)
    {
        int previous = _clipPlaneCount;
        if (transform.M12 == 0 && transform.M21 == 0) return previous;
        if (_clipPlaneCount + 4 > _clipPlanes.Length) Array.Resize(ref _clipPlanes, Math.Max(_clipPlanes.Length * 2, _clipPlaneCount + 4));
        Vector2 a = Vector2.Transform(new Vector2(bounds.Left, bounds.Top), transform) * _scale;
        Vector2 b = Vector2.Transform(new Vector2(bounds.Right, bounds.Top), transform) * _scale;
        Vector2 c = Vector2.Transform(new Vector2(bounds.Right, bounds.Bottom), transform) * _scale;
        Vector2 d = Vector2.Transform(new Vector2(bounds.Left, bounds.Bottom), transform) * _scale;
        float orientation = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X) >= 0 ? 1 : -1;
        AddClipPlane(a, b, orientation); AddClipPlane(b, c, orientation); AddClipPlane(c, d, orientation); AddClipPlane(d, a, orientation);
        _frameBatch?.SetClipPlanes(_clipPlanes, _clipPlaneCount);
        return previous;
    }

    /// <summary>Restores the active clip prefix after drawing a descendant.</summary>
    /// <param name="count">The prefix captured before entering the descendant.</param>
    internal void RestoreVisualClip(int count)
    {
        if (_clipPlaneCount == count)
            return;
        _clipPlaneCount = count;
        _frameBatch?.SetClipPlanes(_clipPlanes, count);
    }

    /// <summary>Appends an inward edge equation in physical viewport coordinates.</summary>
    private void AddClipPlane(Vector2 a, Vector2 b, float orientation)
    {
        float x = (a.Y - b.Y) * orientation, y = (b.X - a.X) * orientation;
        _clipPlanes[_clipPlaneCount++] = new Vector3(x, y, -x * a.X - y * a.Y);
    }

    internal void RestoreClip(Bounds2 previous, int previousPlanes)
    {
        EnsureDrawing();
        RestoreVisualClip(previousPlanes);
        SetControl(_currentBounds, previous, _opacity, true, _visualTransform);
    }

    /// <summary>Draws a borrowed texture region through the existing UI rendering pipeline.</summary>
    /// <param name="region">The region to draw.</param>
    /// <param name="destination">The destination in local coordinates.</param>
    /// <param name="tint">The premultiplied tint before control opacity is applied.</param>
    public void DrawTextureRegion(ITextureRegion region, Bounds2 destination, Color tint)
        => DrawTextureRegion(region, destination, tint, TextureAlphaMode.Premultiplied);

    /// <summary>Draws a borrowed texture region with an explicit source alpha representation.</summary>
    /// <param name="region">The region to draw.</param>
    /// <param name="destination">The destination in local coordinates.</param>
    /// <param name="tint">The premultiplied tint before control opacity is applied.</param>
    /// <param name="alphaMode">The representation shared by the region's source textures.</param>
    public void DrawTextureRegion(ITextureRegion region, Bounds2 destination, Color tint, TextureAlphaMode alphaMode)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(region);
        ControlAlpha.Validate(alphaMode);
        TextureAlphaMode previous = _regionAlphaMode;
        _regionAlphaMode = alphaMode;

        try
        {
            region.Draw(this, destination, tint);
        }
        finally
        {
            _regionAlphaMode = previous;
        }
    }

    /// <inheritdoc/>
    /// <remarks>UI regions are submitted in drawing order through the existing sprite path. Skewed local quads are not supported.</remarks>
    void IFrameBatch.AddFrame(Texture2D texture, QuadTransform transform, PixelBounds2 sourceBounds, Color color, float layerDepth)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(texture);

        if (!float.IsFinite(layerDepth))
            throw new ArgumentOutOfRangeException(nameof(layerDepth));

        if (transform.Skew != Vector2.Zero)
            throw new NotSupportedException("Skewed texture region frames are not supported by the UI sprite path.");

        if (sourceBounds.Width <= 0 || sourceBounds.Height <= 0)
            return;

        Vector2 sourceSize = new(sourceBounds.Width, sourceBounds.Height);
        Color tint = color * _opacity;

        if (_regionAlphaMode == TextureAlphaMode.Straight)
            tint = ControlAlpha.StraightTint(color, tint.A);

        DrawSprite(texture, new Vector2(transform.Position.X, transform.Position.Y), (Rectangle)sourceBounds,
            tint, transform.Rotation, transform.Origin * sourceSize, transform.Scale / sourceSize,
            SpriteEffects.None, layerDepth, _regionAlphaMode);
    }

    /// <summary>
    /// Sets the target viewport and positive DPI scale between draw calls.
    /// </summary>
    public void SetViewport(Rectangle viewport, float scale = 1)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_active)
            throw new InvalidOperationException("Cannot resize during drawing.");
        if (!float.IsFinite(scale) || scale <= 0)
            throw new ArgumentOutOfRangeException(nameof(scale));
        if (viewport.Width <= 0 || viewport.Height <= 0 || viewport.X < 0 || viewport.Y < 0 || (long)viewport.X + viewport.Width > int.MaxValue || (long)viewport.Y + viewport.Height > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(viewport));
        if (!float.IsFinite(viewport.Width / scale) || !float.IsFinite(viewport.Height / scale))
            throw new ArgumentOutOfRangeException(nameof(scale));
        _viewport = viewport;
        _scale = scale;
    }

    /// <summary>
    /// Draws a filled rectangle in the current control's local coordinates.
    /// </summary>
    /// <param name="bounds">The destination bounds in local coordinates.</param>
    /// <param name="color">The premultiplied fill color.</param>
    public void FillRectangle(Bounds2 bounds, Color color)
    {
        EnsureDrawing();
        if (bounds.Width <= 0 || bounds.Height <= 0 || color.A == 0)
            return;
        Vector2 start = SnapDrawPosition(new Vector2(bounds.Left, bounds.Top));
        Vector2 end = SnapDrawPosition(new Vector2(bounds.Right, bounds.Bottom));
        Vector2 size = end - start;
        if (size.X > 0 && size.Y > 0)
            DrawSprite(_white, start, null, color * _opacity, 0, Vector2.Zero, size, SpriteEffects.None, 0);
    }

    /// <summary>
    /// Fills a rectangular control area using the supplied brush.
    /// </summary>
    /// <param name="bounds">The destination bounds in local coordinates.</param>
    /// <param name="brush">The brush that defines the fill.</param>
    /// <exception cref="ArgumentNullException">The brush is null.</exception>
    public void FillRectangle(Bounds2 bounds, Brush brush)
        => FillRectangle(bounds, brush, 1f);

    /// <summary>
    /// Fills a rectangular control area using a brush and additional opacity.
    /// </summary>
    /// <param name="bounds">The destination bounds in local coordinates.</param>
    /// <param name="brush">The brush defining the fill.</param>
    /// <param name="opacity">The additional opacity between zero and one.</param>
    /// <exception cref="ArgumentNullException">The brush is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The opacity is invalid.</exception>
    public void FillRectangle(Bounds2 bounds, Brush brush, float opacity)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(brush);

        if (!float.IsFinite(opacity) || opacity < 0f || opacity > 1f)
            throw new ArgumentOutOfRangeException(nameof(opacity));

        if (bounds.Width <= 0f || bounds.Height <= 0f || brush.Opacity == 0f || opacity == 0f)
            return;

        float previous = _opacity;
        _opacity *= opacity;

        try
        {
            brush.Draw(this, bounds);
        }
        finally
        {
            _opacity = previous;
        }
    }

    /// <summary>
    /// Draws a line in control-local coordinates through the active ordered batch.
    /// </summary>
    public void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1)
    {
        EnsureDrawing();
        Vector2 delta = end - start;
        float length = delta.Length();
        if (!float.IsFinite(length) || !float.IsFinite(thickness) || thickness <= 0)
            throw new ArgumentOutOfRangeException(nameof(thickness));
        if (length == 0)
            return;
        DrawSprite(_white, start, null, color * _opacity, MathF.Atan2(delta.Y, delta.X), new Vector2(0, .5f), new Vector2(length, thickness), SpriteEffects.None, 0);
    }

    /// <summary>
    /// Draws a line using a brush in control-local coordinates.
    /// </summary>
    /// <param name="start">The starting position.</param>
    /// <param name="end">The ending position.</param>
    /// <param name="brush">The brush defining the line appearance.</param>
    /// <param name="thickness">The positive line thickness.</param>
    /// <param name="opacity">The additional opacity between zero and one.</param>
    /// <exception cref="ArgumentNullException">The brush is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The geometry or opacity is invalid.</exception>
    public void DrawLine(Vector2 start, Vector2 end, Brush brush, float thickness = 1f, float opacity = 1f)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(brush);

        if (!float.IsFinite(opacity) || opacity < 0f || opacity > 1f)
            throw new ArgumentOutOfRangeException(nameof(opacity));

        Vector2 delta = end - start;
        float length = delta.Length();

        if (!float.IsFinite(length) || !float.IsFinite(thickness) || thickness <= 0f)
            throw new ArgumentOutOfRangeException(nameof(thickness));

        if (length == 0f || opacity == 0f || brush.Opacity == 0f)
            return;

        if (brush.TryGetColor(out Color color))
        {
            DrawLine(start, end, color * opacity, thickness);
            return;
        }

        Bounds2 bounds = _currentBounds;
        Bounds2 clip = _currentClip;
        Matrix previous = _visualTransform;
        float previousOpacity = _opacity;
        Vector2 origin = new(bounds.X, bounds.Y);

        Matrix transform = Matrix.CreateTranslation(-origin.X, -origin.Y, 0f)
            * Matrix.CreateRotationZ(MathF.Atan2(delta.Y, delta.X))
            * Matrix.CreateTranslation(origin.X + start.X, origin.Y + start.Y, 0f)
            * previous;

        try
        {
            SetControl(bounds, clip, previousOpacity, true, transform);
            FillRectangle(new Bounds2(0f, -thickness / 2f, length, thickness), brush, opacity);
        }
        finally
        {
            SetControl(bounds, clip, previousOpacity, true, previous);
        }
    }


    /// <summary>
    /// Draws a borrowed premultiplied texture crop in local coordinates.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="source">The rectangle in source pixels.</param>
    /// <param name="destination">The local destination bounds.</param>
    /// <param name="tint">The premultiplied UI tint.</param>
    public void DrawTexture(Texture2D texture, Rectangle source, Bounds2 destination, Color tint)
        => DrawTexture(texture, source, destination, tint, TextureAlphaMode.Premultiplied);

    /// <summary>
    /// Draws a borrowed texture crop with an explicit source alpha representation.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="source">The rectangle in source pixels.</param>
    /// <param name="destination">The local destination bounds.</param>
    /// <param name="tint">The premultiplied UI tint, independent of the source representation.</param>
    /// <param name="alphaMode">The source texture's alpha representation.</param>
    /// <remarks>Both modes composite into the same premultiplied UI target without copying textures.</remarks>
    public void DrawTexture(Texture2D texture, Rectangle source, Bounds2 destination, Color tint, TextureAlphaMode alphaMode)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(texture);
        ControlAlpha.Validate(alphaMode);

        if (source.Width <= 0 || source.Height <= 0 || destination.Width <= 0 || destination.Height <= 0)
            return;

        Vector2 start = SnapDrawPosition(new Vector2(destination.Left, destination.Top));
        Vector2 end = SnapDrawPosition(new Vector2(destination.Right, destination.Bottom));
        Vector2 size = end - start;
        Color color = tint * _opacity;

        if (alphaMode == TextureAlphaMode.Straight)
            color = ControlAlpha.StraightTint(tint, color.A);

        if (size.X > 0 && size.Y > 0)
            DrawSprite(texture, start, source, color, 0, Vector2.Zero,
                new Vector2(size.X / source.Width, size.Y / source.Height), SpriteEffects.None, 0, alphaMode);
    }

    /// <summary>
    /// Draws an inward rectangular border in local coordinates.
    /// </summary>
    public void StrokeRectangle(Bounds2 bounds, Color color, float thickness)
    {
        EnsureDrawing();
        if (thickness <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
            return;
        float t = MathF.Min(thickness, MathF.Min(bounds.Width, bounds.Height) / 2);
        FillRectangle(new Bounds2(bounds.X, bounds.Y, bounds.Width, t), color);
        FillRectangle(new Bounds2(bounds.X, bounds.Bottom - t, bounds.Width, t), color);
        FillRectangle(new Bounds2(bounds.X, bounds.Y + t, t, bounds.Height - 2 * t), color);
        FillRectangle(new Bounds2(bounds.Right - t, bounds.Y + t, t, bounds.Height - 2 * t), color);
    }

    /// <summary>Draws an inward rectangular border using a brush.</summary>
    /// <param name="bounds">The destination bounds in local coordinates.</param>
    /// <param name="brush">The brush defining the border appearance.</param>
    /// <param name="thickness">The inward border thickness.</param>
    /// <exception cref="ArgumentNullException">The brush is null.</exception>
    public void StrokeRectangle(Bounds2 bounds, Brush brush, float thickness)
        => StrokeRectangle(bounds, brush, thickness, 1f);

    /// <summary>
    /// Draws an inward rectangular border using a brush and additional opacity.
    /// </summary>
    /// <param name="bounds">The destination bounds in local coordinates.</param>
    /// <param name="brush">The brush defining the border appearance.</param>
    /// <param name="thickness">The inward border thickness.</param>
    /// <param name="opacity">The additional opacity between zero and one.</param>
    /// <exception cref="ArgumentNullException">The brush is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The opacity is invalid.</exception>
    public void StrokeRectangle(Bounds2 bounds, Brush brush, float thickness, float opacity)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(brush);

        if (!float.IsFinite(opacity) || opacity < 0f || opacity > 1f)
            throw new ArgumentOutOfRangeException(nameof(opacity));

        if (thickness <= 0 || bounds.Width <= 0 || bounds.Height <= 0 || brush.Opacity == 0f || opacity == 0f)
            return;

        if (brush.TryGetColor(out Color color))
        {
            StrokeRectangle(bounds, color * opacity, thickness);
            return;
        }

        float t = MathF.Min(thickness, MathF.Min(bounds.Width, bounds.Height) / 2);
        FillRectangle(new Bounds2(bounds.X, bounds.Y, bounds.Width, t), brush, opacity);
        FillRectangle(new Bounds2(bounds.X, bounds.Bottom - t, bounds.Width, t), brush, opacity);
        FillRectangle(new Bounds2(bounds.X, bounds.Y + t, t, bounds.Height - 2 * t), brush, opacity);
        FillRectangle(new Bounds2(bounds.Right - t, bounds.Y + t, t, bounds.Height - 2 * t), brush, opacity);
    }

    /// <summary>Gets or sets the effective mode of the control currently being drawn.</summary>
    internal FontRenderingMode TextRenderingMode
    {
        get;
        set;
    }

    /// <summary>
    /// Draws text using the current local origin and composed opacity.
    /// </summary>
    public void DrawText(IFont font, string text, Vector2 position, Color color) => DrawText(font, text, position, color, 1f);

    /// <summary>Draws text with independent horizontal compression.</summary>
    /// <param name="font">The font to draw.</param>
    /// <param name="text">The text to draw.</param>
    /// <param name="position">The local text origin.</param>
    /// <param name="color">The text tint.</param>
    /// <param name="scaleX">The horizontal scale between zero and one.</param>
    public void DrawText(IFont font, string text, Vector2 position, Color color, float scaleX)
    {
        if (!float.IsFinite(scaleX) || scaleX < 0 || scaleX > 1)
            throw new ArgumentOutOfRangeException(nameof(scaleX));
        if (scaleX == 0) return;
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(text);
        position = SnapDrawPosition(position);
        FontRenderingMode mode = TextRenderingMode == FontRenderingMode.Default ? font.RenderingMode : TextRenderingMode;
        font = font.WithRenderingMode(mode);
        SamplerState? sampler = mode switch
        {
            FontRenderingMode.Pixel => SamplerState.PointClamp,
            FontRenderingMode.Smooth or FontRenderingMode.Precise => SamplerState.LinearClamp,
            _ => null
        };

        if (_frameBatch is not null && !_legacyControl && font.CanDrawGlyphs)
        {
            EndLegacy();
            SamplerState? previousSampler = _frameBatch.GlyphSamplerOverride;
            _frameBatch.GlyphSamplerOverride = sampler;
            try
            {
                font.DrawGlyphs(_frameBatch, text, new TextTransform(new Point2(position.X, position.Y), scale: new Vector2(scaleX, 1)), color * _opacity);
            }
            finally
            {
                _frameBatch.GlyphSamplerOverride = previousSampler;
            }
        }
        else
        {
            _legacyControl = true;
            EnsureLegacy(sampler: sampler);
            if (scaleX == 1f)
                font.Draw(_batch!, text, position, color * _opacity);
            else
            {
                EndLegacy();
                Matrix previous = _visualTransform;
                try
                {
                    _visualTransform = Matrix.CreateTranslation(-position.X - _currentBounds.X, 0, 0) * Matrix.CreateScale(scaleX, 1, 1) * Matrix.CreateTranslation(position.X + _currentBounds.X, 0, 0) * previous;
                    EnsureLegacy(sampler: sampler);
                    font.Draw(_batch!, text, position, color * _opacity);
                }
                finally
                {
                    EndLegacy();
                    _visualTransform = previous;
                }
            }
        }
    }

    /// <summary>
    /// Draws text using a brush, horizontal scaling and additional opacity.
    /// </summary>
    /// <param name="font">The font to draw.</param>
    /// <param name="text">The text to draw.</param>
    /// <param name="position">The local text origin.</param>
    /// <param name="brush">The brush defining the text appearance.</param>
    /// <param name="scaleX">The horizontal scale between zero and one.</param>
    /// <param name="opacity">The additional opacity between zero and one.</param>
    /// <exception cref="ArgumentNullException">The font, text or brush is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The scale or opacity is invalid.</exception>
    /// <exception cref="NotSupportedException">The brush requires unsupported text masking.</exception>
    public void DrawText(IFont font, string text, Vector2 position, Brush brush, float scaleX = 1f, float opacity = 1f)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(brush);

        if (!float.IsFinite(scaleX) || scaleX < 0f || scaleX > 1f)
            throw new ArgumentOutOfRangeException(nameof(scaleX));

        if (!float.IsFinite(opacity) || opacity < 0f || opacity > 1f)
            throw new ArgumentOutOfRangeException(nameof(opacity));

        if (scaleX == 0f || opacity == 0f || brush.Opacity == 0f || text.Length == 0)
            return;

        if (!brush.TryGetColor(out Color color))
            throw new NotSupportedException("The brush requires text masking, which is not supported.");

        DrawText(font, text, position, color * opacity, scaleX);
    }

    internal void Begin()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_active)
            throw new InvalidOperationException("Context is already drawing.");
        _previousViewport = GraphicsDevice.Viewport;
        _previousScissor = GraphicsDevice.ScissorRectangle;
        _previousBlend = GraphicsDevice.BlendState;
        _previousDepth = GraphicsDevice.DepthStencilState;
        _previousRasterizer = GraphicsDevice.RasterizerState;
        _previousSampler = GraphicsDevice.SamplerStates[0];
        _active = true;
        try
        {
            GraphicsDevice.Viewport = new Viewport(_viewport);
            _frameBatch?.Begin(_viewport.Width, _viewport.Height);
        }
        catch
        {
            End();
            throw;
        }
    }

    internal void SetControl(Bounds2 bounds, Bounds2 clip, float opacity, bool preserveCompatibility = false, Matrix? visualTransform = null)
    {
        bool compatibility = preserveCompatibility && _legacyControl;
        EndLegacy();
        _legacyControl = compatibility;
        _opacity = opacity;
        _visualTransform = visualTransform ?? Matrix.Identity;
        _currentBounds = bounds;
        _currentClip = clip;
        if (_frameBatch is not null)
        {
            Rectangle pixels = ToPixelClip(clip, _viewport, _scale);
            _frameBatch.SetControl(new Vector2(bounds.X, bounds.Y), _scale, new Bounds2(pixels.X - _viewport.X, pixels.Y - _viewport.Y, pixels.Width, pixels.Height), _visualTransform);
            if (_legacyControl)
                EnsureLegacy();
        }
        else
            EnsureLegacy();
    }

    /// <summary>Aligns a local draw position to the nearest device pixel.</summary>
    /// <param name="position">The unsnapped position relative to the current control.</param>
    /// <returns>The pixel-aligned position in the same local coordinates.</returns>
    private Vector2 SnapDrawPosition(Vector2 position)
    {
        if (_visualTransform != Matrix.Identity)
            return position;
        var origin = new Vector2(_currentBounds.X, _currentBounds.Y);
        Vector2 pixels = (origin + position) * _scale;
        return new Vector2(MathF.Floor(pixels.X + 0.5f), MathF.Floor(pixels.Y + 0.5f)) / _scale - origin;
    }

    /// <summary>Starts or switches the compatibility batch without reordering earlier draws.</summary>
    /// <param name="alphaMode">The representation required by the next sprite.</param>
    /// <param name="sampler">The optional glyph-specific filter; ordinary drawing keeps the original linear filter.</param>
    private void EnsureLegacy(TextureAlphaMode alphaMode = TextureAlphaMode.Premultiplied, SamplerState? sampler = null)
    {
        sampler ??= SamplerState.LinearClamp;

        if (_batchActive && _legacyAlphaMode == alphaMode && ReferenceEquals(_legacySampler, sampler))
            return;

        EndLegacy();
        _frameBatch?.Flush();
        _batch ??= new SpriteBatch(GraphicsDevice);
        GraphicsDevice.ScissorRectangle = ToPixelClip(_currentClip, _viewport, _scale);
        Matrix transform = Matrix.CreateTranslation(_currentBounds.X, _currentBounds.Y, 0) * _visualTransform * Matrix.CreateScale(_scale, _scale, 1);
        BlendState blend = alphaMode == TextureAlphaMode.Straight ? _straightAlphaBlend : BlendState.AlphaBlend;
        _batch.Begin(SpriteSortMode.Deferred, blend, sampler, DepthStencilState.None, _rasterizer, null, transform);
        _legacyAlphaMode = alphaMode;
        _legacySampler = sampler;
        _batchActive = true;
    }

    private void EndLegacy()
    {
        if (!_batchActive)
            return;
        _batchActive = false;
        _batch!.End();
    }

    /// <summary>Routes a textured quad to the active renderer using the requested alpha representation.</summary>
    /// <param name="texture">The borrowed texture.</param>
    /// <param name="position">The local sprite position.</param>
    /// <param name="source">The optional texture crop.</param>
    /// <param name="color">The tint in the requested representation.</param>
    /// <param name="rotation">The rotation in radians.</param>
    /// <param name="origin">The rotation and scale origin.</param>
    /// <param name="scale">The sprite scale.</param>
    /// <param name="effects">The sprite flip flags.</param>
    /// <param name="depth">The sprite depth.</param>
    /// <param name="alphaMode">The source texture representation.</param>
    private void DrawSprite(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth,
        TextureAlphaMode alphaMode = TextureAlphaMode.Premultiplied)
    {
        if (_frameBatch is not null && !_legacyControl)
        {
            EndLegacy();
            _frameBatch.Draw(texture, position, source, color, rotation, origin, scale, effects, depth, alphaMode);
        }
        else
        {
            EnsureLegacy(alphaMode, _textureSamplerSelector?.Invoke(texture));
            _batch!.Draw(texture, position, source, color, rotation, origin, scale, effects, depth);
        }
    }

    /// <summary>
    /// Flushes preceding UI work, invokes a direct scene and restores the UI graphics state.
    /// </summary>
    /// <remarks>The callback receives physical bounds and clipping. Scene shaders own their vertex bindings;
    /// this method restores render targets, viewport, blend/depth/rasterizer state and texture/sampler slots 0–7.
    /// Call SetFrameTime before drawing a scene viewport.
    /// Callback clears must preserve pixels outside Clip. This operation is not reentrant.</remarks>
    public void DrawScene(Bounds2 localBounds, Action<SceneViewportDrawContext> render)
        => DrawScene(localBounds, render, null);

    /// <summary>
    /// Draws a direct scene, optionally reproducing image compositing over a uniform opaque backdrop.
    /// </summary>
    /// <remarks>Composite RGB is scene RGB plus backdrop RGB times inverse destination alpha.
    /// This preserves the previous premultiplied Image result without reading an off-screen scene texture.</remarks>
    public void DrawScene(Bounds2 localBounds, Action<SceneViewportDrawContext> render, Color? compositeBackground)
    {
        EnsureDrawing();
        ArgumentNullException.ThrowIfNull(render);
        if (_drawingScene) throw new InvalidOperationException("Direct scene rendering cannot be reentered.");
        if (!ControlTransforms.TryGetTranslation(_visualTransform, out Vector2 offset))
        {
            DrawTransformedScene(localBounds, render, compositeBackground);
            return;
        }
        Rectangle clip = ToPixelClip(_currentClip, _viewport, _scale);
        float x = _currentBounds.X + offset.X;
        float y = _currentBounds.Y + offset.Y;
        int left = (int)Math.Floor(_viewport.X + (x + localBounds.X) * _scale);
        int top = (int)Math.Floor(_viewport.Y + (y + localBounds.Y) * _scale);
        int right = (int)Math.Ceiling(_viewport.X + (x + localBounds.Right) * _scale);
        int bottom = (int)Math.Ceiling(_viewport.Y + (y + localBounds.Bottom) * _scale);
        Rectangle bounds = new(left, top, right - left, bottom - top);
        clip = Rectangle.Intersect(clip, bounds);
        if (bounds.Width <= 0 || bounds.Height <= 0 || clip.Width <= 0 || clip.Height <= 0) return;
        EndLegacy();
        _frameBatch?.Flush();
        var device = GraphicsDevice;
        var viewport = device.Viewport; var scissor = device.ScissorRectangle;
        var blend = device.BlendState; var depth = device.DepthStencilState; var rasterizer = device.RasterizerState;
        var usage = device.PresentationParameters.RenderTargetUsage;
        int count = device.RenderTargetCount;
        if (_sceneTargets.Length != count) _sceneTargets = new RenderTargetBinding[count];
        if (count > 0) device.GetRenderTargets(_sceneTargets);
        for (int slot = 0; slot < 8; slot++)
        { _sceneTextures[slot] = device.Textures[slot]; _sceneSamplers[slot] = device.SamplerStates[slot]; }
        _drawingScene = true;
        try
        {
            // Nested scene passes must retain UI pixels already written to the backbuffer.
            if (count == 0) device.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
            device.Viewport = new Viewport(bounds);
            device.ScissorRectangle = clip;
            device.RasterizerState = _sceneRasterizer;
            render(new SceneViewportDrawContext(device, bounds, clip, _opacity, GameTime) { SceneContext = SceneContext });
            if (compositeBackground is { } background)
            {
                if (background.A != 255) throw new ArgumentException("The composite backdrop must be opaque.", nameof(compositeBackground));
                device.Viewport = new Viewport(bounds);
                device.ScissorRectangle = clip;
                _sceneCompositeBatch ??= new SpriteBatch(device);
                _sceneCompositeBatch.Begin(SpriteSortMode.Immediate, _sceneCompositeBlend, SamplerState.PointClamp,
                    DepthStencilState.None, _sceneRasterizer);
                try { _sceneCompositeBatch.Draw(_white, new Rectangle(0, 0, bounds.Width, bounds.Height), background); }
                finally { _sceneCompositeBatch.End(); }
            }
        }
        finally
        {
            try
            {
                int current = device.RenderTargetCount;
                bool changed = current != count;
                if (!changed && current > 0)
                {
                    if (_sceneCurrentTargets.Length != current) _sceneCurrentTargets = new RenderTargetBinding[current];
                    device.GetRenderTargets(_sceneCurrentTargets);
                    for (int i = 0; i < current; i++)
                        if (!ReferenceEquals(_sceneCurrentTargets[i].RenderTarget, _sceneTargets[i].RenderTarget) ||
                            _sceneCurrentTargets[i].ArraySlice != _sceneTargets[i].ArraySlice) { changed = true; break; }
                }
                if (changed) device.SetRenderTargets(_sceneTargets);
                device.PresentationParameters.RenderTargetUsage = usage;
                device.Viewport = viewport; device.ScissorRectangle = scissor;
                device.BlendState = blend; device.DepthStencilState = depth; device.RasterizerState = rasterizer;
                for (int slot = 0; slot < 8; slot++)
                { device.Textures[slot] = _sceneTextures[slot]; device.SamplerStates[slot] = _sceneSamplers[slot]; }
            }
            finally
            {
                _drawingScene = false;
                Array.Clear(_sceneTextures); Array.Clear(_sceneTargets); Array.Clear(_sceneCurrentTargets);
            }
        }
    }

    /// <summary>Renders transformed scene content offscreen, then composes it through the normal affine UI path.</summary>
    private void DrawTransformedScene(Bounds2 localBounds, Action<SceneViewportDrawContext> render, Color? compositeBackground)
    {
        int width = checked((int)Math.Ceiling(localBounds.Width * _scale));
        int height = checked((int)Math.Ceiling(localBounds.Height * _scale));
        if (width <= 0 || height <= 0) return;
        if (compositeBackground is { A: not 255 }) throw new ArgumentException("The composite backdrop must be opaque.", nameof(compositeBackground));
        if (_transformedSceneTarget is null || _transformedSceneTarget.IsDisposed ||
            _transformedSceneTarget.Width != width || _transformedSceneTarget.Height != height)
        {
            EndLegacy();
            _frameBatch?.Flush();
            _transformedSceneTarget?.Dispose();
            _transformedSceneTarget = new RenderTarget2D(GraphicsDevice, width, height, false, SurfaceFormat.Color,
                DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
        }
        DrawSceneToTarget(_transformedSceneTarget, render, Color.Transparent, compositeBackground);
        DrawTexture(_transformedSceneTarget, _transformedSceneTarget.Bounds, localBounds, Color.White);
    }

    internal void DrawSceneToTarget(RenderTarget2D target, Action<SceneViewportDrawContext> render,
        Color clearColor, Color? compositeBackground = null)
    {
        EnsureDrawing();
        if (_drawingScene)
            throw new InvalidOperationException("Scene rendering cannot be reentered.");
        EndLegacy();
        _frameBatch?.Flush();
        var device = GraphicsDevice;
        var viewport = device.Viewport; var scissor = device.ScissorRectangle;
        var blend = device.BlendState; var depth = device.DepthStencilState; var rasterizer = device.RasterizerState;
        var usage = device.PresentationParameters.RenderTargetUsage;
        int count = device.RenderTargetCount;
        if (_sceneTargets.Length != count) _sceneTargets = new RenderTargetBinding[count];
        if (count > 0) device.GetRenderTargets(_sceneTargets);
        for (int slot = 0; slot < 8; slot++) { _sceneTextures[slot] = device.Textures[slot]; _sceneSamplers[slot] = device.SamplerStates[slot]; }
        _drawingScene = true;
        try
        {
            if (count == 0) device.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
            for (int slot = 0; slot < 8; slot++) if (ReferenceEquals(device.Textures[slot], target)) device.Textures[slot] = null;
            device.SetRenderTarget(target);
            Rectangle bounds = target.Bounds;
            device.Viewport = new Viewport(bounds); device.ScissorRectangle = bounds;
            device.RasterizerState = _sceneRasterizer;
            ClearOptions clear = ClearOptions.Target;
            if (target.DepthStencilFormat != DepthFormat.None) clear |= ClearOptions.DepthBuffer;
            if (target.DepthStencilFormat == DepthFormat.Depth24Stencil8) clear |= ClearOptions.Stencil;
            device.Clear(clear, clearColor, 1, 0);
            render(new SceneViewportDrawContext(device, bounds, bounds, 1, GameTime) { SceneContext = SceneContext });
            if (compositeBackground is { } background)
            {
                device.SetRenderTarget(target);
                device.Viewport = new Viewport(bounds); device.ScissorRectangle = bounds;
                _sceneCompositeBatch ??= new SpriteBatch(device);
                _sceneCompositeBatch.Begin(SpriteSortMode.Immediate, _sceneCompositeBlend, SamplerState.PointClamp, DepthStencilState.None, _sceneRasterizer);
                try { _sceneCompositeBatch.Draw(_white, bounds, background); }
                finally { _sceneCompositeBatch.End(); }
            }
        }
        finally
        {
            try
            {
                device.SetRenderTargets(_sceneTargets);
                device.PresentationParameters.RenderTargetUsage = usage;
                device.Viewport = viewport; device.ScissorRectangle = scissor;
                device.BlendState = blend; device.DepthStencilState = depth; device.RasterizerState = rasterizer;
                for (int slot = 0; slot < 8; slot++) { device.Textures[slot] = _sceneTextures[slot]; device.SamplerStates[slot] = _sceneSamplers[slot]; }
            }
            finally { _drawingScene = false; Array.Clear(_sceneTextures); Array.Clear(_sceneTargets); }
        }
    }

    internal static Rectangle ToPixelClip(Bounds2 clip, Rectangle viewport, float scale)
    {
        int left = (int)Math.Clamp(Math.Floor(viewport.X + (double)clip.Left * scale), viewport.Left, (long)viewport.X + viewport.Width);
        int top = (int)Math.Clamp(Math.Floor(viewport.Y + (double)clip.Top * scale), viewport.Top, (long)viewport.Y + viewport.Height);
        int right = (int)Math.Clamp(Math.Ceiling(viewport.X + (double)clip.Right * scale), left, (long)viewport.X + viewport.Width);
        int bottom = (int)Math.Clamp(Math.Ceiling(viewport.Y + (double)clip.Bottom * scale), top, (long)viewport.Y + viewport.Height);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    internal void End()
    {
        if (!_active)
            return;
        try
        {
            try
            {
                EndLegacy();
            }
            finally
            {
                _frameBatch?.End();
            }
        }
        finally
        {
            _active = false;
            GraphicsDevice.Viewport = _previousViewport;
            GraphicsDevice.ScissorRectangle = _previousScissor;
            GraphicsDevice.BlendState = _previousBlend!;
            GraphicsDevice.DepthStencilState = _previousDepth!;
            GraphicsDevice.RasterizerState = _previousRasterizer!;
            GraphicsDevice.SamplerStates[0] = _previousSampler!;
        }
    }

    private void EnsureDrawing()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_active)
            throw new InvalidOperationException("Drawing is only valid inside Control.OnDraw.");
    }

    /// <summary>
    /// Releases owned graphics resources outside a draw call.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        if (_active)
            throw new InvalidOperationException("Cannot dispose during drawing.");
        _batch?.Dispose();
        _frameBatch?.Dispose();
        _white.Dispose();
        _rasterizer.Dispose();
        _sceneRasterizer.Dispose();
        _sceneCompositeBatch?.Dispose();
        _sceneCompositeBlend.Dispose();
        _straightAlphaBlend.Dispose();
        _transformedSceneTarget?.Dispose();
        _disposed = true;
    }

    /// <summary>
    /// Draws an approximate texture silhouette outline using offset texture submissions.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="source">The source rectangle in pixels.</param>
    /// <param name="destination">The original image bounds in local coordinates.</param>
    /// <param name="color">The premultiplied outline modulation color.</param>
    /// <param name="thickness">The outline thickness in logical UI units.</param>
    /// <param name="alphaMode">The source texture's alpha representation.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The thickness is negative or not finite.
    /// </exception>
    /// <remarks>
    /// Black produces a silhouette independent of the source RGB values.
    /// Other colors are multiplied by the source RGB values.
    /// Overlapping submissions may accumulate opacity along translucent edges.
    /// </remarks>
    public void DrawTextureOutline(Texture2D texture, Rectangle source, Bounds2 destination,
        Color color, float thickness, TextureAlphaMode alphaMode)
    {
        if (!float.IsFinite(thickness) || thickness < 0f)
            throw new ArgumentOutOfRangeException(nameof(thickness));

        if (thickness == 0f || color.A == 0)
            return;

        int radius = (int)MathF.Ceiling(MathF.Min(thickness, 8f));
        float step = thickness / radius;

        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if ((x == 0 && y == 0) || x * x + y * y > radius * radius)
                    continue;

                DrawTexture(texture, source,
                    new Bounds2(destination.X + x * step, destination.Y + y * step,
                        destination.Width, destination.Height), color, alphaMode);
            }
        }
    }

}

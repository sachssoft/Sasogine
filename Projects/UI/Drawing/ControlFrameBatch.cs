using System.Collections.Generic;
using MonoGame.Framework.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics;
using System;

namespace Sachssoft.Engine.Controls.Drawing;
/// <summary>
/// Buffers clipped UI geometry in reusable GPU buffers and groups safely compatible draw items.
/// </summary>
/// <remarks>
/// The owning draw context controls the frame lifetime and local coordinate state.
/// Texture ownership stays with the caller. Overlapping items retain painter order;
/// only disjoint items may move past another texture group. Both alpha representations composite into a premultiplied target.
/// </remarks>
public sealed class ControlFrameBatch : IFontGlyphSink, IDisposable
{
    /// <summary>Blends straight RGB into the premultiplied render target.</summary>
    private readonly BlendState _straightAlphaBlend = ControlAlpha.CreateStraightBlend();

    private readonly VertexPositionColorTexture[] _vertices;
    private readonly short[] _indices, _orderedIndices;
    private readonly ControlBatchItem[] _items;
    private readonly ControlBatchGroup[] _groups;
    private readonly DynamicVertexBuffer _vertexBuffer;
    private readonly DynamicIndexBuffer _indexBuffer;
    private readonly BasicEffect? _effect;
    private readonly ControlTextureEffect? _textureEffect;
    private readonly ControlTextureVertex[]? _textureVertices;
    private readonly RenderTargetBinding[] _targetBinding = new RenderTargetBinding[1];
    internal Texture2D? OpaqueWhiteTexture { get; set; }
    /// <summary>
    /// Gets full-target opaque fills replaced by equivalent target-only clears.
    /// </summary>
    public int OpaqueClearCount { get; private set; }
    private readonly Texture2D?[] _slots = new Texture2D?[8];
    private readonly List<ControlTextureRun> _runs = new(4);
    private readonly SamplerState[] _savedSamplers = new SamplerState[7];
    private readonly Texture?[] _savedTextures = new Texture?[7];
    private readonly RasterizerState _rasterizer;
    private int _vertexCount, _indexCount, _itemCount, _groupCount;
    /// <summary>Maps local vertices into physical viewport coordinates.</summary>
    private Matrix _transform = Matrix.Identity;
    private bool _halfPixel;
    private Bounds2 _clip;
    /// <summary>Borrows the drawing context's active clip equations.</summary>
    private Vector3[]? _clipPlanes;
    private int _clipPlaneCount;
    private bool _active, _disposed;
    /// <summary>
    /// Creates reusable CPU/GPU buffers. Capacity is a vertex count between 32 and 65,532.
    /// </summary>
    public ControlFrameBatch(GraphicsDevice graphicsDevice, int capacity = 16384)
        : this(graphicsDevice, capacity, true) { }

    /// <summary>
    /// Creates a batch with an optional compatible OpenGL texture-slot path.
    /// </summary>
    /// <param name="graphicsDevice">The graphics device.</param>
    /// <param name="capacity">The reusable vertex capacity.</param>
    /// <param name="useTextureSlots">Whether OpenGL may merge contiguous texture groups.</param>
    public ControlFrameBatch(GraphicsDevice graphicsDevice, int capacity, bool useTextureSlots)
    {
        GraphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
        if (capacity < 32 || capacity > 65532)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        _vertices = new VertexPositionColorTexture[capacity];
        _indices = new short[capacity * 3];
        _orderedIndices = new short[_indices.Length];
        _items = new ControlBatchItem[capacity / 3];
        _groups = new ControlBatchGroup[_items.Length];
        if (useTextureSlots && PlatformInfo.GraphicsBackend == GraphicsBackend.OpenGL)
        {
            _textureEffect = new ControlTextureEffect(graphicsDevice);
            _textureVertices = new ControlTextureVertex[capacity];
        }
        _vertexBuffer = new DynamicVertexBuffer(graphicsDevice,
            _textureEffect is null ? VertexPositionColorTexture.VertexDeclaration : ControlTextureVertex.Declaration,
            capacity, BufferUsage.WriteOnly);
        _indexBuffer = new DynamicIndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, _indices.Length, BufferUsage.WriteOnly);
        if (_textureEffect is null) _effect = new BasicEffect(graphicsDevice)
        {
            TextureEnabled = true,
            VertexColorEnabled = true,
            LightingEnabled = false
        };
        _rasterizer = new RasterizerState
        {
            CullMode = CullMode.None,
            ScissorTestEnable = false
        };
    }

    /// <inheritdoc/>
    public GraphicsDevice GraphicsDevice { get; }

    /// <summary>Resolves optional sampler overrides for individual textures in the native batch.</summary>
    internal Func<Texture2D, SamplerState?>? TextureSamplerSelector { get; set; }

    /// <summary>Gets or sets a sampler override scoped to the current glyph submission only.</summary>
    internal SamplerState? GlyphSamplerOverride
    {
        get;
        set;
    }

    /// <summary>
    /// Gets draw calls issued by this batch during the current or most recently completed frame.
    /// </summary>
    public int DrawCalls { get; private set; }
    /// <summary>
    /// Gets the number of accepted textured quads during the frame.
    /// </summary>
    public int QuadCount { get; private set; }
    /// <summary>
    /// Gets nonempty buffer submissions during the frame.
    /// </summary>
    public int FlushCount { get; private set; }

    internal void Begin(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_active)
            throw new InvalidOperationException("The frame batch is already active.");
        _halfPixel = GraphicsDevice.UseHalfPixelOffset;
        Matrix projection = Matrix.CreateOrthographicOffCenter(0, width, height, 0, 0, -1);
        if (_halfPixel)
        {
            projection.M41 -= .5f * projection.M11;
            projection.M42 -= .5f * projection.M22;
        }
        if (_textureEffect is not null) _textureEffect.SetProjection(projection);
        else if (_effect is { } basic)
        {
            basic.Projection = projection;
            basic.View = basic.World = Matrix.Identity;
        }
        DrawCalls = QuadCount = FlushCount = OpaqueClearCount = 0;
        _active = true;
    }

    /// <summary>Selects the active inward halfplanes without retaining per-quad allocations.</summary>
    internal void SetClipPlanes(Vector3[] planes, int count) { _clipPlanes = planes; _clipPlaneCount = count; }

    internal void SetControl(Vector2 offset, float scale, Bounds2 pixelClip, Matrix? visualTransform = null)
    {
        _transform = Matrix.CreateTranslation(offset.X, offset.Y, 0)
            * (visualTransform ?? Matrix.Identity) * Matrix.CreateScale(scale, scale, 1);
        // Clipping precedes the projection, so compensate its optional half-pixel translation.
        _clip = _halfPixel ? new Bounds2(pixelClip.X + .5f, pixelClip.Y + .5f, pixelClip.Width, pixelClip.Height) : pixelClip;
    }

    /// <summary>
    /// Appends a premultiplied local textured sprite while preserving the order of overlapping geometry.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="position">The local sprite position.</param>
    /// <param name="source">The optional source crop.</param>
    /// <param name="color">The premultiplied draw tint.</param>
    /// <param name="rotation">The rotation in radians.</param>
    /// <param name="origin">The local sprite origin.</param>
    /// <param name="scale">The sprite scale.</param>
    /// <param name="effects">The sprite flip flags.</param>
    /// <param name="layerDepth">The vertex depth.</param>
    public void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0)
        => Draw(texture, position, source, color, rotation, origin, scale, effects, layerDepth, TextureAlphaMode.Premultiplied);

    /// <summary>Appends a sprite with a tint matching its source alpha representation.</summary>
    /// <param name="texture">The borrowed texture.</param>
    /// <param name="position">The local sprite position.</param>
    /// <param name="source">The optional source crop.</param>
    /// <param name="color">The tint in the specified representation.</param>
    /// <param name="rotation">The rotation in radians.</param>
    /// <param name="origin">The local sprite origin.</param>
    /// <param name="scale">The sprite scale.</param>
    /// <param name="effects">The sprite flip flags.</param>
    /// <param name="layerDepth">The vertex depth.</param>
    /// <param name="alphaMode">The source alpha representation.</param>
    internal void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float layerDepth,
        TextureAlphaMode alphaMode)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(texture);
        Rectangle region = source ?? texture.Bounds;
        if (region.Width <= 0 || region.Height <= 0 || color.A == 0)
            return;
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(rotation) || !float.IsFinite(origin.X) || !float.IsFinite(origin.Y) || !float.IsFinite(scale.X) || !float.IsFinite(scale.Y) || !float.IsFinite(layerDepth))
            throw new ArgumentException("Sprite coordinates must be finite.");
        float u0 = region.Left / (float)texture.Width, v0 = region.Top / (float)texture.Height;
        float u1 = region.Right / (float)texture.Width, v1 = region.Bottom / (float)texture.Height;
        if ((effects & SpriteEffects.FlipHorizontally) != 0)
            (u0, u1) = (u1, u0);
        if ((effects & SpriteEffects.FlipVertically) != 0)
            (v0, v1) = (v1, v0);
        float sin = rotation == 0 ? 0 : MathF.Sin(rotation), cos = rotation == 0 ? 1 : MathF.Cos(rotation);
        float left = -origin.X * scale.X, top = -origin.Y * scale.Y;
        float right = left + region.Width * scale.X, bottom = top + region.Height * scale.Y;
        Vector3 Point(float x, float y) => new(position.X + x * cos - y * sin, position.Y + x * sin + y * cos, layerDepth);
        var tl = new VertexPositionColorTexture(Point(left, top), color, new Vector2(u0, v0));
        var tr = new VertexPositionColorTexture(Point(right, top), color, new Vector2(u1, v0));
        var bl = new VertexPositionColorTexture(Point(left, bottom), color, new Vector2(u0, v1));
        var br = new VertexPositionColorTexture(Point(right, bottom), color, new Vector2(u1, v1));
        DrawQuad(texture, ref tl, ref tr, ref bl, ref br, alphaMode);
    }

    /// <inheritdoc/>
    public void DrawQuad(Texture2D texture, ref VertexPositionColorTexture topLeft, ref VertexPositionColorTexture topRight, ref VertexPositionColorTexture bottomLeft, ref VertexPositionColorTexture bottomRight)
        => DrawQuad(texture, ref topLeft, ref topRight, ref bottomLeft, ref bottomRight, TextureAlphaMode.Premultiplied, GlyphSamplerOverride);

    /// <summary>Buffers clipped geometry without merging incompatible alpha representations.</summary>
    /// <param name="texture">The borrowed texture.</param>
    /// <param name="topLeft">The top-left vertex.</param>
    /// <param name="topRight">The top-right vertex.</param>
    /// <param name="bottomLeft">The bottom-left vertex.</param>
    /// <param name="bottomRight">The bottom-right vertex.</param>
    /// <param name="alphaMode">The source alpha representation.</param>
    /// <param name="samplerOverride">The glyph-specific sampler, or null for ordinary texture sampling.</param>
    private void DrawQuad(Texture2D texture, ref VertexPositionColorTexture topLeft, ref VertexPositionColorTexture topRight, ref VertexPositionColorTexture bottomLeft, ref VertexPositionColorTexture bottomRight,
        TextureAlphaMode alphaMode, SamplerState? samplerOverride = null)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(texture);
        if (_clip.Width <= 0 || _clip.Height <= 0)
            return;
        var a = Transform(topLeft);
        var b = Transform(topRight);
        var c = Transform(bottomLeft);
        var d = Transform(bottomRight);
        float x = MathF.Min(MathF.Min(a.Position.X, b.Position.X), MathF.Min(c.Position.X, d.Position.X));
        float y = MathF.Min(MathF.Min(a.Position.Y, b.Position.Y), MathF.Min(c.Position.Y, d.Position.Y));
        float right = MathF.Max(MathF.Max(a.Position.X, b.Position.X), MathF.Max(c.Position.X, d.Position.X));
        float bottom = MathF.Max(MathF.Max(a.Position.Y, b.Position.Y), MathF.Max(c.Position.Y, d.Position.Y));
        var bounds = new Bounds2(x, y, right - x, bottom - y);
        if (bounds.Width <= 0 || bounds.Height <= 0 || !ControlBatchGeometry.Overlaps(bounds, _clip))
            return;
        if (alphaMode == TextureAlphaMode.Premultiplied && TryClearOpaqueTarget(texture, a, b, c, d))
        {
            QuadCount++;
            return;
        }
        ReadOnlySpan<Vector3> planes = _clipPlanes.AsSpan(0, _clipPlaneCount);
        bool insidePlanes = ControlBatchGeometry.Contains(a.Position, planes) && ControlBatchGeometry.Contains(b.Position, planes)
            && ControlBatchGeometry.Contains(c.Position, planes) && ControlBatchGeometry.Contains(d.Position, planes);
        if (_clipPlaneCount > 0 && (!insidePlanes || x < _clip.Left || right > _clip.Right || y < _clip.Top || bottom > _clip.Bottom))
        {
            if (DrawPlaneClipped(texture, a, b, c, d, planes, Control.Intersect(bounds, _clip), alphaMode, samplerOverride)) QuadCount++;
            return;
        }
        Reserve(14, 30, 2);
        int vertexStart = _vertexCount, indexStart = _indexCount;
        if (x >= _clip.Left && right <= _clip.Right && y >= _clip.Top && bottom <= _clip.Bottom
            && insidePlanes)
        {
            _vertices[_vertexCount++] = a;
            _vertices[_vertexCount++] = b;
            _vertices[_vertexCount++] = c;
            _vertices[_vertexCount++] = d;
            Index(vertexStart);
            Index(vertexStart + 1);
            Index(vertexStart + 2);
            Index(vertexStart + 1);
            Index(vertexStart + 3);
            Index(vertexStart + 2);
        }
        else
        {
            // Clip original triangles independently to preserve their UV/color interpolation.
            Span<VertexPositionColorTexture> clipped = stackalloc VertexPositionColorTexture[12 + _clipPlaneCount];
            AddPolygon(clipped, ControlBatchGeometry.ClipTriangle(a, b, c, _clip, planes, clipped));
            AddPolygon(clipped, ControlBatchGeometry.ClipTriangle(b, d, c, _clip, planes, clipped));
            if (_indexCount == indexStart)
                return;
            bounds = Control.Intersect(bounds, _clip);
        }

        int group = FindGroup(texture, bounds, alphaMode, samplerOverride);
        int item = _itemCount++;
        _items[item] = new ControlBatchItem
        {
            Start = indexStart,
            Count = _indexCount - indexStart,
            Next = -1
        };
        ref var g = ref _groups[group];
        if (g.Last < 0)
            g.First = item;
        else
            _items[g.Last].Next = item;
        g.Last = item;
        g.Bounds = ControlBatchGeometry.Union(g.Bounds, bounds);
        QuadCount++;
    }

    /// <summary>Streams clipped triangles so arbitrary clip depth also works with the smallest batch capacity.</summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="d">The fourth corner.</param>
    /// <param name="planes">The inward clipping planes.</param>
    /// <param name="bounds">The conservative clipped bounds.</param>
    /// <param name="alphaMode">The source alpha representation.</param>
    /// <param name="samplerOverride">The optional glyph-specific sampler.</param>
    /// <returns>Whether any triangles were appended.</returns>
    private bool DrawPlaneClipped(Texture2D texture, VertexPositionColorTexture a, VertexPositionColorTexture b,
        VertexPositionColorTexture c, VertexPositionColorTexture d, ReadOnlySpan<Vector3> planes, Bounds2 bounds, TextureAlphaMode alphaMode, SamplerState? samplerOverride)
    {
        Span<VertexPositionColorTexture> clipped = stackalloc VertexPositionColorTexture[planes.Length + 12];
        bool added = false;
        for (int triangle = 0; triangle < 2; triangle++)
        {
            int count = triangle == 0 ? ControlBatchGeometry.ClipTriangle(a, b, c, _clip, planes, clipped)
                : ControlBatchGeometry.ClipTriangle(b, d, c, _clip, planes, clipped);
            for (int index = 1; index < count - 1; index++)
            {
                Reserve(3, 3, 1);
                int vertex = _vertexCount, start = _indexCount;
                _vertices[_vertexCount++] = clipped[0]; _vertices[_vertexCount++] = clipped[index]; _vertices[_vertexCount++] = clipped[index + 1];
                Index(vertex); Index(vertex + 1); Index(vertex + 2);
                int group = FindGroup(texture, bounds, alphaMode, samplerOverride), item = _itemCount++;
                _items[item] = new ControlBatchItem { Start = start, Count = 3, Next = -1 };
                ref var g = ref _groups[group];
                if (g.Last < 0) g.First = item; else _items[g.Last].Next = item;
                g.Last = item; g.Bounds = ControlBatchGeometry.Union(g.Bounds, bounds);
                added = true;
            }
        }
        return added;
    }

    private bool TryClearOpaqueTarget(Texture2D texture, VertexPositionColorTexture a,
        VertexPositionColorTexture b, VertexPositionColorTexture c, VertexPositionColorTexture d)
    {
        if (_clipPlaneCount > 0) return false;
        if (_textureEffect is null || _halfPixel || QuadCount != 0 || FlushCount != 0 ||
            !ReferenceEquals(texture, OpaqueWhiteTexture) || a.Color.A != 255 ||
            a.Color != b.Color || a.Color != c.Color || a.Color != d.Color ||
            a.Position.Z != 0 || b.Position.Z != 0 || c.Position.Z != 0 || d.Position.Z != 0)
            return false;
        var viewport = GraphicsDevice.Viewport;
        if (viewport.X != 0 || viewport.Y != 0) return false;
        int width, height;
        if (GraphicsDevice.RenderTargetCount == 0)
        {
            width = GraphicsDevice.PresentationParameters.BackBufferWidth;
            height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        }
        else if (GraphicsDevice.RenderTargetCount == 1)
        {
            GraphicsDevice.GetRenderTargets(_targetBinding);
            var target = _targetBinding[0].RenderTarget as RenderTarget2D;
            _targetBinding[0] = default;
            if (target is null) return false;
            width = target.Width; height = target.Height;
        }
        else return false;
        if (viewport.Width != width || viewport.Height != height ||
            _clip.X != 0 || _clip.Y != 0 || _clip.Width != width || _clip.Height != height ||
            a.Position.X != 0 || a.Position.Y != 0 || b.Position.X != width || b.Position.Y != 0 ||
            c.Position.X != 0 || c.Position.Y != height || d.Position.X != width || d.Position.Y != height)
            return false;
        // A known white pixel and opaque constant color cover every sample; depth/stencil stay intact.
        var rasterizer = GraphicsDevice.RasterizerState;
        var blend = GraphicsDevice.BlendState;
        try
        {
            GraphicsDevice.RasterizerState = _rasterizer;
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.Clear(ClearOptions.Target, a.Color, 1, 0);
        }
        finally
        {
            GraphicsDevice.RasterizerState = rasterizer;
            GraphicsDevice.BlendState = blend;
        }
        OpaqueClearCount++;
        return true;
    }

    private VertexPositionColorTexture Transform(VertexPositionColorTexture value)
    {
        value.Position = Vector3.Transform(value.Position, _transform);
        return value;
    }

    private void AddPolygon(ReadOnlySpan<VertexPositionColorTexture> polygon, int count)
    {
        if (count < 3)
            return;
        int start = _vertexCount;
        polygon[..count].CopyTo(_vertices.AsSpan(start));
        _vertexCount += count;
        for (int i = 1; i < count - 1; i++)
        {
            Index(start);
            Index(start + i);
            Index(start + i + 1);
        }
    }

    private void Index(int value) => _indices[_indexCount++] = unchecked((short)value);
    private void Reserve(int vertices, int indices, int items)
    {
        if (_vertexCount + vertices > _vertices.Length || _indexCount + indices > _indices.Length || _itemCount + items > _items.Length)
            Flush();
    }

    /// <summary>Finds or creates a compatible group without crossing overlapping geometry.</summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="bounds">The conservative geometry bounds.</param>
    /// <param name="alphaMode">The source alpha representation.</param>
    /// <param name="samplerOverride">The optional glyph-specific sampler.</param>
    /// <returns>The selected group index.</returns>
    private int FindGroup(Texture2D texture, Bounds2 bounds, TextureAlphaMode alphaMode, SamplerState? samplerOverride)
    {
        // Conservative union bounds can reject a safe merge, but cannot permit an unsafe one.
        int first = Math.Max(0, _groupCount - 32);
        for (int i = _groupCount - 1; i >= first; i--)
        {
            ref var g = ref _groups[i];
            if (ReferenceEquals(g.Texture, texture) && g.AlphaMode == alphaMode && ReferenceEquals(g.SamplerOverride, samplerOverride))
                return i;
            if (ControlBatchGeometry.Overlaps(g.Bounds, bounds))
                break;
        }

        int index = _groupCount++;
        _groups[index] = new ControlBatchGroup
        {
            Texture = texture,
            AlphaMode = alphaMode,
            SamplerOverride = samplerOverride,
            Bounds = bounds,
            First = -1,
            Last = -1
        };
        return index;
    }

    /// <summary>
    /// Submits pending geometry; also acts as an explicit ordering barrier for external drawing.
    /// </summary>
    public void Flush()
    {
        EnsureActive();
        if (_indexCount == 0)
            return;
        int index = 0;
        for (int i = 0; i < _groupCount; i++)
        {
            ref var group = ref _groups[i];
            group.StartIndex = index;
            for (int item = group.First; item >= 0; item = _items[item].Next)
            {
                var entry = _items[item];
                Array.Copy(_indices, entry.Start, _orderedIndices, index, entry.Count);
                index += entry.Count;
            }

            group.IndexCount = index - group.StartIndex;
        }

        if (_textureEffect is not null)
        {
            BuildTextureRuns(index);
            _vertexBuffer.SetData(_textureVertices!, 0, _vertexCount, SetDataOptions.Discard);
        }
        else _vertexBuffer.SetData(_vertices, 0, _vertexCount, SetDataOptions.Discard);
        _indexBuffer.SetData(_orderedIndices, 0, index, SetDataOptions.Discard);
        GraphicsDevice.SetVertexBuffer(_vertexBuffer);
        GraphicsDevice.Indices = _indexBuffer;
        GraphicsDevice.BlendState = BlendState.AlphaBlend;
        GraphicsDevice.DepthStencilState = DepthStencilState.None;
        GraphicsDevice.RasterizerState = _rasterizer;
        GraphicsDevice.SamplerStates[0] = SamplerState.PointClamp;
        if (_textureEffect is not null) DrawTextureRuns();
        else
        {
            for (int i = 0; i < _groupCount; i++)
            {
                ref var g = ref _groups[i];
                _effect!.Texture = g.Texture;
                _effect.CurrentTechnique.Passes[0].Apply();
                GraphicsDevice.BlendState = g.AlphaMode == TextureAlphaMode.Straight ? _straightAlphaBlend : BlendState.AlphaBlend;
                GraphicsDevice.SamplerStates[0] = g.SamplerOverride ??
                    (g.Texture is { } texture ? TextureSamplerSelector?.Invoke(texture) : null) ?? SamplerState.PointClamp;
                GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, g.StartIndex, g.IndexCount / 3);
                DrawCalls++;
            }
        }

        // Retain the original post-flush blend contract for callers drawing external geometry.
        GraphicsDevice.BlendState = BlendState.AlphaBlend;
        FlushCount++;
        Array.Clear(_groups, 0, _groupCount);
        _vertexCount = _indexCount = _itemCount = _groupCount = 0;
    }

    /// <summary>Combines contiguous groups into texture-slot runs with a uniform blend state.</summary>
    /// <param name="indexCount">The number of ordered indices.</param>
    private void BuildTextureRuns(int indexCount)
    {
        _runs.Clear();
        Array.Clear(_slots);
        for (int i = 0; i < _vertexCount; i++)
        {
            ref var source = ref _vertices[i];
            _textureVertices![i] = new ControlTextureVertex { Position = source.Position,
                Color = source.Color, TextureCoordinate = source.TextureCoordinate };
        }
        int used = 0, startIndex = 0;
        TextureAlphaMode alphaMode = _groups[0].AlphaMode;
        SamplerState? samplerOverride = _groups[0].SamplerOverride;
        for (int i = 0; i < _groupCount; i++)
        {
            ref var group = ref _groups[i];
            if (group.AlphaMode != alphaMode || !ReferenceEquals(group.SamplerOverride, samplerOverride))
            {
                AddTextureRun(startIndex, group.StartIndex - startIndex, alphaMode, samplerOverride);
                Array.Clear(_slots);
                used = 0;
                startIndex = group.StartIndex;
                alphaMode = group.AlphaMode;
                samplerOverride = group.SamplerOverride;
            }

            int slot = 0;

            while (slot < used && !ReferenceEquals(_slots[slot], group.Texture))
                slot++;
            if (slot == 8)
            {
                AddTextureRun(startIndex, group.StartIndex - startIndex, alphaMode, samplerOverride);
                Array.Clear(_slots);
                used = slot = 0;
                startIndex = group.StartIndex;
            }
            if (slot == used) { _slots[used++] = group.Texture; }
            int endIndex = group.StartIndex + group.IndexCount;
            for (int n = group.StartIndex; n < endIndex; n++)
                _textureVertices![(ushort)_orderedIndices[n]].TextureSlot = slot;
        }
        AddTextureRun(startIndex, indexCount - startIndex, alphaMode, samplerOverride);
        Array.Clear(_slots);
    }

    /// <summary>Records a nonempty run of texture slots with the specified alpha representation.</summary>
    /// <param name="start">The first index.</param>
    /// <param name="count">The number of indices.</param>
    /// <param name="alphaMode">The shared source alpha representation.</param>
    /// <param name="samplerOverride">The optional glyph-specific sampler shared by the run.</param>
    private void AddTextureRun(int start, int count, TextureAlphaMode alphaMode, SamplerState? samplerOverride) => _runs.Add(new ControlTextureRun(start, count,
        _slots[0], _slots[1], _slots[2], _slots[3], _slots[4], _slots[5], _slots[6], _slots[7], alphaMode, samplerOverride));

    private void DrawTextureRuns()
    {
        for (int i = 1; i < 8; i++)
        {
            _savedSamplers[i - 1] = GraphicsDevice.SamplerStates[i];
            _savedTextures[i - 1] = GraphicsDevice.Textures[i];
        }
        try
        {
            foreach (var run in _runs)
            {
                _textureEffect!.Apply(run);
                GraphicsDevice.BlendState = run.AlphaMode == TextureAlphaMode.Straight ? _straightAlphaBlend : BlendState.AlphaBlend;
                for (int slot = 0; slot < 8; slot++)
                {
                    // The effect binds Texture0 to unused slots. Keep every binding of the same texture consistent.
                    if ((run.GetTexture(slot) ?? run.Texture0) is { } texture)
                        GraphicsDevice.SamplerStates[slot] = run.SamplerOverride ?? TextureSamplerSelector?.Invoke(texture) ?? SamplerState.LinearClamp;
                }
                GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, run.StartIndex, run.IndexCount / 3);
                DrawCalls++;
            }
        }
        finally
        {
            for (int i = 1; i < 8; i++)
            {
                GraphicsDevice.SamplerStates[i] = _savedSamplers[i - 1];
                GraphicsDevice.Textures[i] = _savedTextures[i - 1];
            }
            Array.Clear(_savedTextures);
            _runs.Clear();
        }
    }

    internal void End()
    {
        if (!_active)
            return;
        try
        {
            Flush();
        }
        finally
        {
            Array.Clear(_groups, 0, _groupCount);
            _vertexCount = _indexCount = _itemCount = _groupCount = 0;
            _active = false;
        }
    }

    private void EnsureActive()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_active)
            throw new InvalidOperationException("The frame batch is only valid during control drawing.");
    }

    /// <summary>
    /// Releases owned buffers and effect; caller-owned textures are retained.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        if (_active)
            throw new InvalidOperationException("Cannot dispose an active frame batch.");
        _vertexBuffer.Dispose();
        _indexBuffer.Dispose();
        _effect?.Dispose();
        _textureEffect?.Dispose();
        _rasterizer.Dispose();
        _straightAlphaBlend.Dispose();
        _disposed = true;
    }
}

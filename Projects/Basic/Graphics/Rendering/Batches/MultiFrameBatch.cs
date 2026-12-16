using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Graphics.Cameras;
using Sachssoft.Engine.Resources;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Batches frames from multiple textures with optional global depth ordering.
/// </summary>
/// <remarks>
/// <para>
/// Frames using the same texture are rendered together through an internal
/// <see cref="FrameBatch"/>, reducing texture changes and draw calls.
/// </para>
/// <para>
/// Deferred mode retains the existing texture grouping. Depth-ordered modes
/// sort all submitted frames and glyphs across textures, batching consecutive
/// items with the same texture without changing the sorted order.
/// </para>
/// </remarks>
public sealed class MultiFrameBatch : IFrameBatch, IDisposable
{
    /// <summary>Maps source textures to their reusable group indices.</summary>
    private readonly Dictionary<Texture2D, int> _groupLookup = [];

    /// <summary>Renders frames and glyphs using a single source texture.</summary>
    private readonly FrameBatch _frameBatch;

    /// <summary>Reusable groups holding submitted frames and glyphs.</summary>
    private readonly List<FrameGroup> _groups = [];

    /// <summary>Reusable draw order across all texture groups.</summary>
    private readonly List<OrderedEntry> _orderedEntries = [];

    /// <summary>Whether the batch has been disposed.</summary>
    private bool _disposed;

    /// <summary>Whether the batch is currently accepting submissions.</summary>
    private bool _isBegun;

    /// <summary>Ordering mode of the active batch.</summary>
    private DrawBatchMode _batchMode;

    /// <summary>Camera used for drawing the active batch.</summary>
    private ICamera? _camera;

    /// <summary>Shader used for drawing the active batch.</summary>
    private IShader? _shader;

    /// <summary>Number of texture groups used by the active batch.</summary>
    private int _groupCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiFrameBatch"/> class.
    /// </summary>
    /// <param name="graphicsDevice">
    /// Graphics device used for rendering.
    /// </param>
    /// <param name="initialCapacity">
    /// Initial capacity of the underlying frame batch.
    /// </param>
    public MultiFrameBatch(
        GraphicsDevice graphicsDevice,
        int initialCapacity = 1024)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);

        _frameBatch = new FrameBatch(
            graphicsDevice,
            initialCapacity);
    }

    /// <summary>
    /// Starts collecting frames.
    /// </summary>
    /// <param name="shader">
    /// Shader used for rendering.
    /// </param>
    /// <param name="camera">
    /// Camera used for rendering.
    /// </param>
    public void Begin(IShader shader, ICamera camera)
    {
        Begin(shader, camera, DrawBatchMode.Deferred);
    }

    /// <summary>
    /// Starts rendering using the specified batching and ordering mode.
    /// </summary>
    /// <param name="shader">Shader used for rendering.</param>
    /// <param name="camera">Camera used for rendering.</param>
    /// <param name="batchMode">Ordering mode; defaults to the existing texture grouping.</param>
    /// <exception cref="ArgumentOutOfRangeException">The batching mode is not defined.</exception>
    public void Begin(IShader shader, ICamera camera, DrawBatchMode batchMode = DrawBatchMode.Deferred)
    {
        ThrowIfDisposed();

        if (_isBegun)
        {
            throw new InvalidOperationException(
                "Batch is already active. Call End() before Begin().");
        }

        ArgumentNullException.ThrowIfNull(shader);
        ArgumentNullException.ThrowIfNull(camera);

        if (batchMode is not (DrawBatchMode.Deferred or DrawBatchMode.Immediate or
            DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
            throw new ArgumentOutOfRangeException(nameof(batchMode));

        _batchMode = batchMode;
        _shader = shader;
        _camera = camera;

        _groupLookup.Clear();
        _orderedEntries.Clear();
        _groupCount = 0;

        _isBegun = true;
    }

    /// <summary>
    /// Adds a frame at a world position.
    /// </summary>
    /// <param name="texture">
    /// Texture containing the frame.
    /// </param>
    /// <param name="position">
    /// World position of the frame.
    /// </param>
    /// <param name="sourceBounds">
    /// Pixel bounds inside the texture.
    /// </param>
    /// <param name="color">
    /// Color tint.
    /// </param>
    public void AddFrame(
        Texture2D texture,
        Point2 position,
        PixelBounds2 sourceBounds,
        Color color)
    {
        AddFrame(texture, position, sourceBounds, color, 0f);
    }

    /// <summary>Adds a frame at a world position with the specified sorting depth.</summary>
    /// <param name="texture">Texture containing the frame.</param>
    /// <param name="position">World position of the frame.</param>
    /// <param name="sourceBounds">Pixel bounds inside the source texture.</param>
    /// <param name="color">Color tint.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(Texture2D texture, Point2 position, PixelBounds2 sourceBounds, Color color,
        float layerDepth = 0f)
    {
        QuadTransform transform = new()
        {
            Position = position,
            Scale = Vector2.One,
            Rotation = 0f,
            Origin = Vector2.Zero
        };

        AddFrame(
            texture,
            transform,
            sourceBounds,
            color,
            layerDepth);
    }

    /// <summary>
    /// Adds a transformed frame.
    /// </summary>
    /// <param name="texture">
    /// Texture containing the frame.
    /// </param>
    /// <param name="transform">
    /// Transformation applied to the frame.
    /// </param>
    /// <param name="sourceBounds">
    /// Pixel bounds inside the texture.
    /// </param>
    /// <param name="color">
    /// Color tint.
    /// </param>
    public void AddFrame(
        Texture2D texture,
        QuadTransform transform,
        PixelBounds2 sourceBounds,
        Color color)
    {
        AddFrame(texture, transform, sourceBounds, color, 0f);
    }

    /// <summary>Adds a transformed frame with the specified sorting depth.</summary>
    /// <param name="texture">Texture containing the frame.</param>
    /// <param name="transform">World transformation of the frame.</param>
    /// <param name="sourceBounds">Pixel bounds inside the source texture.</param>
    /// <param name="color">Color tint.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(Texture2D texture, QuadTransform transform, PixelBounds2 sourceBounds, Color color,
        float layerDepth = 0f)
    {
        ThrowIfDisposed();
        ThrowIfNotBegun();

        ArgumentNullException.ThrowIfNull(texture);

        if (!float.IsFinite(layerDepth))
            throw new ArgumentOutOfRangeException(nameof(layerDepth));

        if (_batchMode == DrawBatchMode.Immediate)
        {
            _frameBatch.Begin(_shader!, _camera!, texture, DrawBatchMode.Immediate);

            try
            {
                _frameBatch.AddFrame(transform, sourceBounds, color);
            }
            finally
            {
                _frameBatch.End();
            }

            return;
        }

        FrameGroup group = GetGroup(texture, out int groupIndex);
        int itemIndex = group.Frames.Count;
        group.Frames.Add(new FrameEntry(transform, sourceBounds, color));
        RecordOrder(layerDepth, groupIndex, itemIndex, false);
    }

    /// <summary>Adds a frame using its own atlas page and source region.</summary>
    /// <param name="frameSet">The frame's atlas collection.</param>
    /// <param name="frame">The frame data, including its texture index.</param>
    /// <param name="transform">The world transformation.</param>
    /// <param name="color">The tint color.</param>
    public void AddFrame(IFrameSet frameSet, FrameData frame, QuadTransform transform, Color color)
    {
        AddFrame(frameSet, frame, transform, color, 0f);
    }

    /// <summary>Adds an atlas frame with the specified sorting depth.</summary>
    /// <param name="frameSet">The atlas collection containing the texture page.</param>
    /// <param name="frame">The atlas frame data.</param>
    /// <param name="transform">The world transformation.</param>
    /// <param name="color">The tint color.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(IFrameSet frameSet, FrameData frame, QuadTransform transform, Color color,
        float layerDepth = 0f)
    {
        ArgumentNullException.ThrowIfNull(frameSet);
        AddFrame(frameSet.GetTexture(frame), transform, frame.SourceBounds, color, layerDepth);
    }

    /// <summary>Adds a tile using its own atlas page and source region.</summary>
    /// <param name="frameSet">The tile's atlas collection.</param>
    /// <param name="frame">The tile data, including its texture index.</param>
    /// <param name="transform">The world transformation.</param>
    /// <param name="color">The tint color.</param>
    public void AddFrame(ITileFrameSet frameSet, TileFrameData frame, QuadTransform transform, Color color)
    {
        AddFrame(frameSet, frame, transform, color, 0f);
    }

    /// <summary>Adds an atlas tile with the specified sorting depth.</summary>
    /// <param name="frameSet">The atlas collection containing the texture page.</param>
    /// <param name="frame">The atlas frame data.</param>
    /// <param name="transform">The world transformation.</param>
    /// <param name="color">The tint color.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(ITileFrameSet frameSet, TileFrameData frame, QuadTransform transform, Color color,
        float layerDepth = 0f)
    {
        ArgumentNullException.ThrowIfNull(frameSet);
        AddFrame(frameSet.GetTexture(frame), transform, frame.SourceBounds, color, layerDepth);
    }

    /// <summary>Adds a frame at a position using its own atlas page.</summary>
    /// <param name="frameSet">The frame's atlas collection.</param>
    /// <param name="frame">The frame data.</param>
    /// <param name="position">The world position.</param>
    /// <param name="color">The tint color.</param>
    public void AddFrame(IFrameSet frameSet, FrameData frame, Point2 position, Color color)
    {
        AddFrame(frameSet, frame, position, color, 0f);
    }

    /// <summary>Adds an atlas frame with the specified sorting depth.</summary>
    /// <param name="frameSet">The atlas collection containing the texture page.</param>
    /// <param name="frame">The atlas frame data.</param>
    /// <param name="position">The world position.</param>
    /// <param name="color">The tint color.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(IFrameSet frameSet, FrameData frame, Point2 position, Color color,
        float layerDepth = 0f)
    {
        ArgumentNullException.ThrowIfNull(frameSet);
        AddFrame(frameSet.GetTexture(frame), position, frame.SourceBounds, color, layerDepth);
    }

    /// <summary>Adds a tile at a position using its own atlas page.</summary>
    /// <param name="frameSet">The tile's atlas collection.</param>
    /// <param name="frame">The tile data.</param>
    /// <param name="position">The world position.</param>
    /// <param name="color">The tint color.</param>
    public void AddFrame(ITileFrameSet frameSet, TileFrameData frame, Point2 position, Color color)
    {
        AddFrame(frameSet, frame, position, color, 0f);
    }

    /// <summary>Adds an atlas tile with the specified sorting depth.</summary>
    /// <param name="frameSet">The atlas collection containing the texture page.</param>
    /// <param name="frame">The atlas frame data.</param>
    /// <param name="position">The world position.</param>
    /// <param name="color">The tint color.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(ITileFrameSet frameSet, TileFrameData frame, Point2 position, Color color,
        float layerDepth = 0f)
    {
        ArgumentNullException.ThrowIfNull(frameSet);
        AddFrame(frameSet.GetTexture(frame), position, frame.SourceBounds, color, layerDepth);
    }

    /// <summary>
    /// Renders collected frames and glyphs according to the active ordering mode.
    /// </summary>
    public void End()
    {
        ThrowIfDisposed();
        ThrowIfNotBegun();

        try
        {
            if (_batchMode is DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack)
            {
                RenderOrdered();
                return;
            }

            IShader shader = _shader!;
            ICamera camera = _camera!;

            for (int i = 0; i < _groupCount; i++)
            {
                FrameGroup group = _groups[i];
                Texture2D texture = group.Texture!;

                _frameBatch.Begin(
                    shader,
                    camera,
                    texture);

                List<FrameEntry> frames = group.Frames;

                for (int j = 0; j < frames.Count; j++)
                {
                    FrameEntry frame = frames[j];

                    _frameBatch.AddFrame(
                        frame.Transform,
                        frame.SourceBounds,
                        frame.Color);
                }

                foreach (var glyph in group.Glyphs)
                    _frameBatch.AddGlyphQuad(glyph.TopLeft, glyph.TopRight, glyph.BottomLeft, glyph.BottomRight);

                _frameBatch.End();
            }
        }
        finally
        {
            Clear();
            _isBegun = false;
        }
    }

    /// <summary>
    /// Releases graphics resources used by this batch.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _frameBatch.Dispose();

        _groups.Clear();
        _groupLookup.Clear();
        _orderedEntries.Clear();

        _disposed = true;

        GC.SuppressFinalize(this);
    }

    /// <summary>Adds a glyph quad at the default sorting depth.</summary>
    /// <param name="texture">Texture containing the glyph.</param>
    /// <param name="topLeft">Top-left glyph vertex.</param>
    /// <param name="topRight">Top-right glyph vertex.</param>
    /// <param name="bottomLeft">Bottom-left glyph vertex.</param>
    /// <param name="bottomRight">Bottom-right glyph vertex.</param>
    internal void AddGlyphQuad(Texture2D texture, in VertexPositionColorTexture topLeft,
        in VertexPositionColorTexture topRight, in VertexPositionColorTexture bottomLeft,
        in VertexPositionColorTexture bottomRight)
    {
        AddGlyphQuad(texture, topLeft, topRight, bottomLeft, bottomRight, 0f);
    }

    /// <summary>Adds a glyph quad with the specified sorting depth.</summary>
    /// <param name="texture">Texture containing the glyph.</param>
    /// <param name="topLeft">Top-left glyph vertex.</param>
    /// <param name="topRight">Top-right glyph vertex.</param>
    /// <param name="bottomLeft">Bottom-left glyph vertex.</param>
    /// <param name="bottomRight">Bottom-right glyph vertex.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    internal void AddGlyphQuad(Texture2D texture, in VertexPositionColorTexture topLeft,
        in VertexPositionColorTexture topRight, in VertexPositionColorTexture bottomLeft,
        in VertexPositionColorTexture bottomRight, float layerDepth)
    {
        ThrowIfDisposed();
        ThrowIfNotBegun();

        ArgumentNullException.ThrowIfNull(texture);

        if (!float.IsFinite(layerDepth))
            throw new ArgumentOutOfRangeException(nameof(layerDepth));

        if (_batchMode == DrawBatchMode.Immediate)
        {
            _frameBatch.Begin(_shader!, _camera!, texture, DrawBatchMode.Immediate);

            try
            {
                _frameBatch.AddGlyphQuad(topLeft, topRight, bottomLeft, bottomRight);
            }
            finally
            {
                _frameBatch.End();
            }

            return;
        }

        FrameGroup group = GetGroup(texture, out int groupIndex);
        int itemIndex = group.Glyphs.Count;
        group.Glyphs.Add((topLeft, topRight, bottomLeft, bottomRight));
        RecordOrder(layerDepth, groupIndex, itemIndex, true);
    }

    /// <summary>
    /// Records a submission for global depth sorting when an ordered mode is active.
    /// </summary>
    /// <param name="layerDepth">Depth of the submitted item.</param>
    /// <param name="groupIndex">Index of its texture group.</param>
    /// <param name="itemIndex">Index within the group's frame or glyph collection.</param>
    /// <param name="isGlyph">Whether the item is a glyph rather than a frame.</param>
    private void RecordOrder(float layerDepth, int groupIndex, int itemIndex, bool isGlyph)
    {
        if (_batchMode is not (DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
            return;

        float depth = _batchMode == DrawBatchMode.BackToFront ? -layerDepth : layerDepth;
        _orderedEntries.Add(new OrderedEntry(depth, _orderedEntries.Count, groupIndex, itemIndex, isGlyph));
    }

    /// <summary>
    /// Sorts all submissions by depth and draws consecutive items using the same texture together.
    /// </summary>
    private void RenderOrdered()
    {
        _orderedEntries.Sort(static (left, right) =>
        {
            int order = left.Depth.CompareTo(right.Depth);
            return order != 0 ? order : left.Sequence.CompareTo(right.Sequence);
        });

        int index = 0;

        while (index < _orderedEntries.Count)
        {
            int groupIndex = _orderedEntries[index].GroupIndex;
            FrameGroup group = _groups[groupIndex];
            _frameBatch.Begin(_shader!, _camera!, group.Texture);

            try
            {
                do
                {
                    OrderedEntry entry = _orderedEntries[index++];

                    if (entry.IsGlyph)
                    {
                        var glyph = group.Glyphs[entry.ItemIndex];
                        _frameBatch.AddGlyphQuad(glyph.TopLeft, glyph.TopRight, glyph.BottomLeft, glyph.BottomRight);
                    }
                    else
                    {
                        FrameEntry frame = group.Frames[entry.ItemIndex];
                        _frameBatch.AddFrame(frame.Transform, frame.SourceBounds, frame.Color);
                    }
                }
                while (index < _orderedEntries.Count && _orderedEntries[index].GroupIndex == groupIndex);
            }
            finally
            {
                _frameBatch.End();
            }
        }
    }

    /// <summary>Obtains or creates a group for the specified source texture.</summary>
    /// <param name="texture">Texture used by the group.</param>
    /// <param name="groupIndex">Index of the resulting group.</param>
    /// <returns>The reusable group for the texture.</returns>
    private FrameGroup GetGroup(Texture2D texture, out int groupIndex)
    {
        if (_groupLookup.TryGetValue(
            texture,
            out groupIndex))
        {
            return _groups[groupIndex];
        }

        groupIndex = _groupCount++;

        FrameGroup group;

        if (groupIndex < _groups.Count)
        {
            group = _groups[groupIndex];
            group.Frames.Clear();
            group.Glyphs.Clear();
        }
        else
        {
            group = new FrameGroup();
            _groups.Add(group);
        }

        group.Texture = texture;

        _groupLookup.Add(
            texture,
            groupIndex);

        return group;
    }

    /// <summary>Clears submitted items and releases active batch references for reuse.</summary>
    private void Clear()
    {
        _groupLookup.Clear();
        _orderedEntries.Clear();

        for (int i = 0; i < _groupCount; i++)
        {
            FrameGroup group = _groups[i];

            group.Texture = null;
            group.Frames.Clear();
            group.Glyphs.Clear();
        }

        _groupCount = 0;
        _shader = null;
        _camera = null;
    }

    /// <summary>Rejects submissions outside an active batch.</summary>
    private void ThrowIfNotBegun()
    {
        if (!_isBegun)
        {
            throw new InvalidOperationException(
                "Batch has not been started. Call Begin() first.");
        }
    }

    /// <summary>Rejects operations after disposal.</summary>
    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    /// <summary>Stores submissions sharing a single source texture.</summary>
    private sealed class FrameGroup
    {
        /// <summary>Glyph quads collected for this atlas page.</summary>
        public readonly List<(VertexPositionColorTexture TopLeft, VertexPositionColorTexture TopRight,
            VertexPositionColorTexture BottomLeft, VertexPositionColorTexture BottomRight)> Glyphs = [];

        /// <summary>Textured frames collected for this atlas page.</summary>
        public readonly List<FrameEntry> Frames = [];

        /// <summary>Source texture of the current group, or null when unused.</summary>
        public Texture2D? Texture;
    }

    /// <summary>Stores a submitted frame without expanding its geometry.</summary>
    private readonly struct FrameEntry
    {
        /// <summary>Creates a frame submission.</summary>
        /// <param name="transform">World transformation of the frame.</param>
        /// <param name="sourceBounds">Atlas pixel bounds of the frame.</param>
        /// <param name="color">Tint color of the frame.</param>
        public FrameEntry(QuadTransform transform, PixelBounds2 sourceBounds, Color color)
        {
            Transform = transform;
            SourceBounds = sourceBounds;
            Color = color;
        }

        /// <summary>Gets the world transformation.</summary>
        public QuadTransform Transform
        {
            get;
        }

        /// <summary>Gets the source region of the frame.</summary>
        public PixelBounds2 SourceBounds
        {
            get;
        }

        /// <summary>Gets the tint color.</summary>
        public Color Color
        {
            get;
        }
    }

    /// <summary>Identifies one submission and its stable global sorting key.</summary>
    private readonly struct OrderedEntry
    {
        /// <summary>Creates a global sorting entry.</summary>
        /// <param name="depth">Depth key in ascending sort order.</param>
        /// <param name="sequence">Original submission index.</param>
        /// <param name="groupIndex">Index of the texture group.</param>
        /// <param name="itemIndex">Index within the frame or glyph collection.</param>
        /// <param name="isGlyph">Whether the submission is a glyph.</param>
        public OrderedEntry(float depth, int sequence, int groupIndex, int itemIndex, bool isGlyph)
        {
            Depth = depth;
            Sequence = sequence;
            GroupIndex = groupIndex;
            ItemIndex = itemIndex;
            IsGlyph = isGlyph;
        }

        /// <summary>Gets the depth key used for sorting.</summary>
        public float Depth
        {
            get;
        }

        /// <summary>Gets the original submission index for equal-depth ordering.</summary>
        public int Sequence
        {
            get;
        }

        /// <summary>Gets the texture group index.</summary>
        public int GroupIndex
        {
            get;
        }

        /// <summary>Gets the item index within its collection.</summary>
        public int ItemIndex
        {
            get;
        }

        /// <summary>Gets whether the submission represents a glyph.</summary>
        public bool IsGlyph
        {
            get;
        }
    }
}

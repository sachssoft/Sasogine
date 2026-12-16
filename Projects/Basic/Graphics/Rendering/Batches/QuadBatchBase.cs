using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Graphics.Cameras;
using System;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Base class for tile based rendering batches.
/// </summary>
/// <remarks>
/// Provides shared GPU rendering functionality for different tile systems
/// such as orthogonal, isometric and hexagonal tile layouts.
/// 
/// The class manages dynamic vertex buffers, index buffers, textures,
/// shaders and quad generation. Derived classes are responsible for
/// converting tile coordinates into world transformations.
/// </remarks>
public abstract class QuadBatchBase : IDisposable
{
    /// <summary>Graphics device used to upload and draw quads.</summary>
    private readonly GraphicsDevice _graphicsDevice;

    /// <summary>Reusable sort keys containing depth and submission index.</summary>
    private (float Depth, int Index)[] _sortEntries = [];

    /// <summary>Whether the batch has been started.</summary>
    private bool _isBegun;

    /// <summary>Whether graphics resources have been released.</summary>
    private bool _disposed;

    /// <summary>Ordering mode for the active batch.</summary>
    private DrawBatchMode _batchMode;

    /// <summary>Small upload buffer used when each quad is rendered immediately.</summary>
    private DynamicVertexBuffer? _immediateVertexBuffer;

    /// <summary>GPU buffer containing the vertices for the current draw.</summary>
    private DynamicVertexBuffer? _vertexBuffer;

    /// <summary>Camera used by the active shader.</summary>
    private ICamera? _camera;

    /// <summary>Shader used by the active batch.</summary>
    private IShader? _shader;

    /// <summary>GPU buffer containing the quad triangle indices.</summary>
    private IndexBuffer? _indexBuffer;

    /// <summary>Number of quads the current buffers can hold.</summary>
    private int _capacity;

    /// <summary>Number of submitted quads awaiting rendering.</summary>
    private int _quadCount;

    /// <summary>Number of submitted vertices awaiting rendering.</summary>
    private int _vertexCount;

    /// <summary>Reusable triangle indices for all allocated quads.</summary>
    private int[] _indices;

    /// <summary>Source texture used by the active batch.</summary>
    private Texture2D? _texture;

    /// <summary>Reusable vertex buffer for depth-ordered quad uploads.</summary>
    private VertexPositionColorNormalTexture[] _sortedVertices = [];

    /// <summary>Vertices stored in their original submission order.</summary>
    private VertexPositionColorNormalTexture[] _vertices;

    /// <summary>
    /// Creates a new tile batch.
    /// </summary>
    /// <param name="graphicsDevice">
    /// Graphics device used for rendering.
    /// </param>
    /// <param name="initialCapacity">
    /// Initial tile capacity.
    /// </param>
    protected QuadBatchBase(
        GraphicsDevice graphicsDevice,
        int initialCapacity = 1024)
    {
        _graphicsDevice = graphicsDevice;

        _capacity = initialCapacity;

        _vertices =
            new VertexPositionColorNormalTexture[
                _capacity * 4];

        _indices =
            new int[
                _capacity * 6];

        BuildIndices();

        CreateBuffers();
    }

    /// <summary>Gets the source texture of the active batch, or null when inactive or untextured.</summary>
    protected Texture2D? BoundTexture
    {
        get
        {
            ThrowIfDisposed();
            return _isBegun ? _texture : null;
        }
    }

    /// <summary>
    /// Starts rendering in deferred submission order.
    /// </summary>
    /// <param name="shader">Shader used to render the batch.</param>
    /// <param name="camera">Camera used for the drawing transformation.</param>
    /// <param name="texture">Optional texture sampled by the shader.</param>
    public virtual void Begin(IShader shader, ICamera camera, Texture2D? texture)
    {
        BeginCore(shader, camera, texture, DrawBatchMode.Deferred);
    }

    /// <summary>
    /// Starts rendering with the specified batching and ordering mode.
    /// </summary>
    /// <param name="shader">Shader used to render the batch.</param>
    /// <param name="camera">Camera used for the drawing transformation.</param>
    /// <param name="texture">Optional texture sampled by the shader.</param>
    /// <param name="batchMode">Ordering mode; defaults to deferred submission order.</param>
    public virtual void Begin(IShader shader, ICamera camera, Texture2D? texture = null,
        DrawBatchMode batchMode = DrawBatchMode.Deferred)
    {
        if (batchMode == DrawBatchMode.Deferred)
            Begin(shader, camera, texture);
        else
            BeginCore(shader, camera, texture, batchMode);
    }

    /// <summary>
    /// Draws the accumulated tiles.
    /// </summary>
    public virtual void End()
    {
        ThrowIfDisposed();

        if (!_isBegun)
            throw new InvalidOperationException(
                "Batch has not been started. Call Begin() first.");

        try
        {
            if (_quadCount != 0)
                Render(GetOrderedVertices());
        }
        finally
        {
            _quadCount = 0;
            _vertexCount = 0;

            _isBegun = false;
        }
    }

    /// <summary>
    /// Releases all graphics resources used by this tile batch.
    /// </summary>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the tile batch has already been disposed.
    /// </exception>
    public void Dispose()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(
                nameof(QuadBatchBase));
        }

        _immediateVertexBuffer?.Dispose();
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();

        _disposed = true;
    }

    /// <summary>
    /// Adds a textured quad using a transformation matrix.
    /// </summary>
    /// <param name="transform">
    /// Transformation applied to the quad.
    /// </param>
    /// <param name="sourceBounds">
    /// Pixel bounds inside the source texture.
    /// </param>
    /// <param name="color">
    /// Color tint applied to the quad.
    /// </param>
    protected void AddQuad(Matrix transform, PixelBounds2 sourceBounds, Color color)
    {
        AddQuad(transform, sourceBounds, color, 0f);
    }

    /// <summary>
    /// Adds a textured quad with a sorting depth that does not change its geometry.
    /// </summary>
    /// <param name="transform">Transformation applied to the quad.</param>
    /// <param name="sourceBounds">Pixel bounds inside the source texture.</param>
    /// <param name="color">Color tint applied to the quad.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    protected void AddQuad(Matrix transform, PixelBounds2 sourceBounds, Color color, float layerDepth = 0f)
    {
        ThrowIfDisposed();

        if (!_isBegun)
            throw new InvalidOperationException(
                "Batch must be started with Begin() before adding quads.");

        if (!float.IsFinite(layerDepth))
            throw new ArgumentOutOfRangeException(nameof(layerDepth));

        EnsureCapacity();

        int vertex =
            _quadCount * 4;

        Vector3 normal =
            new(0, 0, -1);

        Vector2 uv0 = GetUV(
            sourceBounds.Left,
            sourceBounds.Top);

        Vector2 uv1 = GetUV(
            sourceBounds.Right,
            sourceBounds.Top);

        Vector2 uv2 = GetUV(
            sourceBounds.Right,
            sourceBounds.Bottom);

        Vector2 uv3 = GetUV(
            sourceBounds.Left,
            sourceBounds.Bottom);

        _vertices[vertex + 0] =
            CreateVertex(
                new Vector3(0, 0, 0),
                color,
                normal,
                transform,
                uv0);

        _vertices[vertex + 1] =
            CreateVertex(
                new Vector3(1, 0, 0),
                color,
                normal,
                transform,
                uv1);

        _vertices[vertex + 2] =
            CreateVertex(
                new Vector3(1, 1, 0),
                color,
                normal,
                transform,
                uv2);

        _vertices[vertex + 3] =
            CreateVertex(
                new Vector3(0, 1, 0),
                color,
                normal,
                transform,
                uv3);

        CompleteQuad(layerDepth);
    }

    /// <summary>
    /// Adds a glyph quad at the default sorting depth.
    /// </summary>
    /// <param name="topLeft">Top-left glyph vertex.</param>
    /// <param name="topRight">Top-right glyph vertex.</param>
    /// <param name="bottomLeft">Bottom-left glyph vertex.</param>
    /// <param name="bottomRight">Bottom-right glyph vertex.</param>
    internal void AddGlyphQuad(in VertexPositionColorTexture topLeft, in VertexPositionColorTexture topRight,
        in VertexPositionColorTexture bottomLeft, in VertexPositionColorTexture bottomRight)
    {
        ThrowIfDisposed();

        if (!_isBegun)
            throw new InvalidOperationException("Batch must be started before adding glyphs.");

        EnsureCapacity();
        int vertex = _quadCount * 4;
        Vector3 normal = new(0, 0, -1);
        _vertices[vertex] = new(topLeft.Position, topLeft.Color, normal, topLeft.TextureCoordinate);
        _vertices[vertex + 1] = new(topRight.Position, topRight.Color, normal, topRight.TextureCoordinate);
        _vertices[vertex + 2] = new(bottomRight.Position, bottomRight.Color, normal, bottomRight.TextureCoordinate);
        _vertices[vertex + 3] = new(bottomLeft.Position, bottomLeft.Color, normal, bottomLeft.TextureCoordinate);
        CompleteQuad(0f);
    }

    /// <summary>
    /// Initializes a batch using the selected shader, camera, texture and mode.
    /// </summary>
    /// <param name="shader">Shader used to render the batch.</param>
    /// <param name="camera">Camera used for the drawing transformation.</param>
    /// <param name="texture">Optional source texture.</param>
    /// <param name="batchMode">Ordering mode for the new batch.</param>
    private void BeginCore(IShader shader, ICamera camera, Texture2D? texture, DrawBatchMode batchMode)
    {
        ThrowIfDisposed();

        if (_isBegun)
            throw new InvalidOperationException(
                "Batch is already active. Call End() before Begin().");

        if (batchMode is not (DrawBatchMode.Deferred or DrawBatchMode.Immediate or
            DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
            throw new ArgumentOutOfRangeException(nameof(batchMode));

        _batchMode = batchMode;
        _shader = shader ?? throw new ArgumentNullException(nameof(shader));
        _camera = camera ?? throw new ArgumentNullException(nameof(camera));

        _texture = texture;

        _quadCount = 0;
        _vertexCount = 0;

        _isBegun = true;
    }

    /// <summary>
    /// Records a submitted quad and renders it immediately when requested.
    /// </summary>
    /// <param name="layerDepth">Sorting depth of the submitted quad.</param>
    private void CompleteQuad(float layerDepth)
    {
        if (_batchMode is DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack)
        {
            if (_sortEntries.Length < _capacity)
                Array.Resize(ref _sortEntries, _capacity);

            float depth = _batchMode == DrawBatchMode.BackToFront ? -layerDepth : layerDepth;
            _sortEntries[_quadCount] = (depth, _quadCount);
        }

        _quadCount++;
        _vertexCount += 4;

        if (_batchMode == DrawBatchMode.Immediate)
        {
            try
            {
                Render(_vertices);
            }
            finally
            {
                _quadCount = 0;
                _vertexCount = 0;
            }
        }
    }

    /// <summary>
    /// Returns submitted vertices in the required drawing order.
    /// </summary>
    /// <returns>The original or depth-ordered reusable vertex array.</returns>
    private VertexPositionColorNormalTexture[] GetOrderedVertices()
    {
        if (_quadCount < 2 || _batchMode is not (DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
            return _vertices;

        if (_sortedVertices.Length < _vertices.Length)
            Array.Resize(ref _sortedVertices, _vertices.Length);

        Array.Sort(_sortEntries, 0, _quadCount);

        for (int i = 0; i < _quadCount; i++)
            Array.Copy(_vertices, _sortEntries[i].Index * 4, _sortedVertices, i * 4, 4);

        return _sortedVertices;
    }

    /// <summary>
    /// Converts atlas pixel coordinates to normalized texture coordinates.
    /// </summary>
    /// <param name="x">Horizontal pixel coordinate.</param>
    /// <param name="y">Vertical pixel coordinate.</param>
    /// <returns>Normalized coordinates, or zero when no texture is assigned.</returns>
    private Vector2 GetUV(
        int x,
        int y)
    {
        if (_texture == null)
            return Vector2.Zero;

        return new Vector2(
            x / (float)_texture.Width,
            y / (float)_texture.Height);
    }

    /// <summary>
    /// Creates a transformed vertex for a textured quad.
    /// </summary>
    /// <param name="position">Local position of the vertex.</param>
    /// <param name="color">Vertex tint.</param>
    /// <param name="normal">Vertex normal.</param>
    /// <param name="transform">Matrix transforming the local position.</param>
    /// <param name="uv">Normalized texture coordinates.</param>
    /// <returns>The transformed vertex.</returns>
    private static VertexPositionColorNormalTexture CreateVertex(
        Vector3 position,
        Color color,
        Vector3 normal,
        Matrix transform,
        Vector2 uv)
    {
        return new VertexPositionColorNormalTexture(
            Vector3.Transform(
                position,
                transform),
            color,
            normal,
            uv);
    }

    /// <summary>Grows the CPU and GPU buffers when the next quad would exceed capacity.</summary>
    private void EnsureCapacity()
    {
        if (_quadCount < _capacity)
            return;

        _capacity *= 2;

        Array.Resize(ref _vertices, _capacity * 4);
        Array.Resize(ref _indices, _capacity * 6);

        BuildIndices();
        CreateBuffers();
    }

    /// <summary>Builds triangle indices for every allocated quad.</summary>
    private void BuildIndices()
    {
        for (int i = 0; i < _capacity; i++)
        {
            int vertex = i * 4;
            int index = i * 6;

            _indices[index + 0] = vertex + 0;
            _indices[index + 1] = vertex + 1;
            _indices[index + 2] = vertex + 2;
            _indices[index + 3] = vertex + 2;
            _indices[index + 4] = vertex + 3;
            _indices[index + 5] = vertex + 0;
        }
    }

    /// <summary>Recreates GPU buffers and uploads the reusable quad indices.</summary>
    private void CreateBuffers()
    {
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();

        _vertexBuffer =
            new DynamicVertexBuffer(
                _graphicsDevice,
                typeof(VertexPositionColorNormalTexture),
                _vertices.Length,
                BufferUsage.WriteOnly);

        _indexBuffer =
            new IndexBuffer(
                _graphicsDevice,
                IndexElementSize.ThirtyTwoBits,
                _indices.Length,
                BufferUsage.WriteOnly);

        _indexBuffer.SetData(
            _indices);
    }

    /// <summary>
    /// Uploads and renders the currently submitted quads.
    /// </summary>
    /// <param name="vertices">Vertices arranged in drawing order.</param>
    private void Render(VertexPositionColorNormalTexture[] vertices)
    {
        if (_shader == null ||
            _camera == null ||
            _quadCount == 0)
        {
            return;
        }

        // Discarding a previously grown buffer for one quad can force large driver allocations.
        DynamicVertexBuffer vertexBuffer = _batchMode == DrawBatchMode.Immediate
            ? _immediateVertexBuffer ??= new DynamicVertexBuffer(
                _graphicsDevice, typeof(VertexPositionColorNormalTexture), 4, BufferUsage.WriteOnly)
            : _vertexBuffer!;

        vertexBuffer.SetData(
            vertices,
            0,
            _vertexCount,
            SetDataOptions.Discard);

        _graphicsDevice.SetVertexBuffer(
            vertexBuffer);

        _graphicsDevice.Indices = _indexBuffer;

        if (_shader is IShaderTransform transform)
        {
            transform.Camera = _camera;
            transform.Transform = Matrix.Identity;
        }

        _shader.Texture = _texture;
        _shader.Color = Color.White;

        _shader.Apply();

        foreach (var pass in _shader.CurrentTechnique.Passes)
        {
            pass.Apply();

            _graphicsDevice.DrawIndexedPrimitives(
                PrimitiveType.TriangleList,
                0,
                0,
                _quadCount * 2);
        }
    }

    /// <summary>Rejects operation on a disposed batch.</summary>
    /// <exception cref="ObjectDisposedException">The batch has been disposed.</exception>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(
                nameof(QuadBatchBase));
        }
    }
}

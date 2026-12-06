using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Cameras;
using Sachssoft.Engine.Graphics.Meshes;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Provides batched rendering for GPU meshes using a shared shader and camera.
/// </summary>
/// <remarks>
/// Meshes are submitted between <see cref="Begin(IShader, ICamera, Texture2D, DrawBatchMode)"/> and <see cref="End"/>.
/// Each mesh may use its own transformation matrix while sharing the same
/// shader, camera and optional texture. Deferred mode preserves submission
/// order, while depth-ordered modes sort by an explicit depth without modifying
/// mesh transformations. Immediate mode renders each mesh when submitted.
/// </remarks>
public sealed class MeshBatch : IDisposable
{
    /// <summary>Graphics device used to draw submitted meshes.</summary>
    private readonly GraphicsDevice _graphicsDevice;

    /// <summary>Reusable collection of meshes awaiting rendering.</summary>
    private readonly List<MeshEntry> _entries;

    /// <summary>Ordering mode of the active batch.</summary>
    private DrawBatchMode _batchMode;

    /// <summary>Camera used by the active shader.</summary>
    private ICamera? _camera;

    /// <summary>Shader used to draw submitted meshes.</summary>
    private IShader? _shader;

    /// <summary>Optional texture shared by all meshes in the active batch.</summary>
    private Texture2D? _texture;

    /// <summary>Whether the batch has been disposed.</summary>
    private bool _disposed;

    /// <summary>Whether the batch is accepting mesh submissions.</summary>
    private bool _isBegun;

    /// <summary>
    /// Creates a new mesh batch.
    /// </summary>
    /// <param name="graphicsDevice">
    /// Graphics device used for rendering.
    /// </param>
    /// <param name="initialCapacity">
    /// Initial mesh capacity.
    /// </param>
    public MeshBatch(
        GraphicsDevice graphicsDevice,
        int initialCapacity = 64)
    {
        _graphicsDevice =
            graphicsDevice ??
            throw new ArgumentNullException(nameof(graphicsDevice));

        if (initialCapacity < 1)
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));

        _entries = new List<MeshEntry>(initialCapacity);
    }

    /// <summary>
    /// Gets the number of meshes currently awaiting rendering; zero in immediate mode.
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Starts rendering.
    /// </summary>
    /// <param name="shader">
    /// Shader used for rendering.
    /// </param>
    /// <param name="camera">
    /// Camera used for rendering.
    /// </param>
    /// <param name="texture">
    /// Optional texture used by the shader.
    /// </param>
    public void Begin(IShader shader, ICamera camera, Texture2D? texture)
    {
        Begin(shader, camera, texture, DrawBatchMode.Deferred);
    }

    /// <summary>Starts rendering with the specified batching and ordering mode.</summary>
    /// <param name="shader">Shader used for rendering.</param>
    /// <param name="camera">Camera used for rendering.</param>
    /// <param name="texture">Optional texture shared by submitted meshes.</param>
    /// <param name="batchMode">Ordering mode; defaults to deferred submission order.</param>
    /// <exception cref="ArgumentOutOfRangeException">The batching mode is not defined.</exception>
    public void Begin(IShader shader, ICamera camera, Texture2D? texture = null,
        DrawBatchMode batchMode = DrawBatchMode.Deferred)
    {
        ThrowIfDisposed();

        if (_isBegun)
            throw new InvalidOperationException(
                "Batch is already active. Call End() before Begin().");

        if (batchMode is not (DrawBatchMode.Deferred or DrawBatchMode.Immediate or
            DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
            throw new ArgumentOutOfRangeException(nameof(batchMode));

        _batchMode = batchMode;
        _shader =
            shader ??
            throw new ArgumentNullException(nameof(shader));

        _camera =
            camera ??
            throw new ArgumentNullException(nameof(camera));

        _texture = texture;

        _entries.Clear();
        _isBegun = true;
    }

    /// <summary>
    /// Adds a mesh using the identity transformation.
    /// </summary>
    /// <param name="mesh">
    /// Mesh to add.
    /// </param>
    public void Add(IMesh mesh)
    {
        Add(mesh, Matrix.Identity);
    }

    /// <summary>
    /// Adds a mesh using the specified transformation.
    /// </summary>
    /// <param name="mesh">
    /// Mesh to add.
    /// </param>
    /// <param name="transform">
    /// Transformation applied to the mesh.
    /// </param>
    public void Add(IMesh mesh, Matrix transform)
    {
        Add(mesh, transform, 0f);
    }

    /// <summary>Adds a mesh with an explicit transformation and sorting depth.</summary>
    /// <param name="mesh">Mesh to add.</param>
    /// <param name="transform">Transformation applied to the mesh.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void Add(IMesh mesh, Matrix transform, float layerDepth = 0f)
    {
        ThrowIfDisposed();

        if (!_isBegun)
            throw new InvalidOperationException(
                "Batch must be started with Begin() before adding meshes.");

        ArgumentNullException.ThrowIfNull(mesh);

        if (!float.IsFinite(layerDepth))
            throw new ArgumentOutOfRangeException(nameof(layerDepth));

        float depth = _batchMode == DrawBatchMode.BackToFront ? -layerDepth : layerDepth;
        MeshEntry entry = new(mesh, transform, depth, _entries.Count);

        if (_batchMode == DrawBatchMode.Immediate)
        {
            PrepareShader(_shader!, _camera!);
            RenderEntry(_shader!, entry);
            return;
        }

        _entries.Add(entry);
    }

    /// <summary>
    /// Adds a typed mesh using the identity transformation.
    /// </summary>
    /// <typeparam name="TVertex">
    /// Vertex type stored by the mesh.
    /// </typeparam>
    /// <param name="mesh">
    /// Mesh to add.
    /// </param>
    public void Add<TVertex>(
        Mesh<TVertex> mesh)
        where TVertex : struct, IVertexType
    {
        Add(
            mesh,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a typed mesh using the specified transformation.
    /// </summary>
    /// <typeparam name="TVertex">
    /// Vertex type stored by the mesh.
    /// </typeparam>
    /// <param name="mesh">
    /// Mesh to add.
    /// </param>
    /// <param name="transform">
    /// Transformation applied to the mesh.
    /// </param>
    public void Add<TVertex>(Mesh<TVertex> mesh, Matrix transform)
        where TVertex : struct, IVertexType
    {
        Add((IMesh)mesh, transform, 0f);
    }

    /// <summary>Adds a typed mesh with an explicit transformation and sorting depth.</summary>
    /// <typeparam name="TVertex">Vertex type stored by the mesh.</typeparam>
    /// <param name="mesh">Mesh to add.</param>
    /// <param name="transform">Transformation applied to the mesh.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void Add<TVertex>(Mesh<TVertex> mesh, Matrix transform, float layerDepth = 0f)
        where TVertex : struct, IVertexType
    {
        Add((IMesh)mesh, transform, layerDepth);
    }

    /// <summary>
    /// Draws the accumulated meshes.
    /// </summary>
    public void End()
    {
        ThrowIfDisposed();

        if (!_isBegun)
            throw new InvalidOperationException(
                "Batch has not been started. Call Begin() first.");

        try
        {
            if (_shader == null ||
                _camera == null ||
                _entries.Count == 0)
                return;

            if (_batchMode is DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack)
            {
                _entries.Sort(static (left, right) =>
                {
                    int order = left.Depth.CompareTo(right.Depth);
                    return order != 0 ? order : left.Sequence.CompareTo(right.Sequence);
                });
            }

            PrepareShader(_shader, _camera);

            foreach (var entry in _entries)
                RenderEntry(_shader, entry);
        }
        finally
        {
            _entries.Clear();

            _shader = null;
            _camera = null;
            _texture = null;

            _isBegun = false;
        }
    }

    /// <summary>
    /// Releases resources used by the mesh batch.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _entries.Clear();

        _shader = null;
        _camera = null;
        _texture = null;

        _disposed = true;
    }

    /// <summary>Sets the shared camera, texture and tint on the active shader.</summary>
    /// <param name="shader">Shader used for rendering.</param>
    /// <param name="camera">Camera used for the drawing transformation.</param>
    private void PrepareShader(IShader shader, ICamera camera)
    {
        if (shader is IShaderTransform shaderTransform)
            shaderTransform.Camera = camera;

        shader.Texture = _texture;
        shader.Color = Color.White;
    }

    /// <summary>Renders a single mesh using its stored transformation.</summary>
    /// <param name="shader">Prepared shader used for rendering.</param>
    /// <param name="entry">Mesh submission containing geometry and transformation.</param>
    private void RenderEntry(IShader shader, in MeshEntry entry)
    {
        if (shader is IShaderTransform transform)
            transform.Transform = entry.Transform;

        shader.Apply();

        _graphicsDevice.SetVertexBuffer(entry.Mesh.VertexBuffer);
        _graphicsDevice.Indices = entry.Mesh.IndexBuffer;

        foreach (var pass in shader.CurrentTechnique.Passes)
        {
            pass.Apply();

            _graphicsDevice.DrawIndexedPrimitives(
                PrimitiveType.TriangleList,
                0,
                0,
                entry.Mesh.IndexCount / 3);
        }
    }

    /// <summary>Rejects operations after disposal.</summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(
                nameof(MeshBatch));
    }

    /// <summary>Stores an individual mesh submission with its stable sorting key.</summary>
    private readonly struct MeshEntry
    {
        /// <summary>Geometry to render.</summary>
        public readonly IMesh Mesh;

        /// <summary>World transformation of the mesh.</summary>
        public readonly Matrix Transform;

        /// <summary>Depth key in ascending sort order.</summary>
        public readonly float Depth;

        /// <summary>Original submission index for equal-depth ordering.</summary>
        public readonly int Sequence;

        /// <summary>Creates a mesh submission.</summary>
        /// <param name="mesh">Geometry to render.</param>
        /// <param name="transform">World transformation of the mesh.</param>
        /// <param name="depth">Depth key in ascending sort order.</param>
        /// <param name="sequence">Original submission index.</param>
        public MeshEntry(IMesh mesh, Matrix transform, float depth, int sequence)
        {
            Mesh = mesh;
            Transform = transform;
            Depth = depth;
            Sequence = sequence;
        }
    }
}

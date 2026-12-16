using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Geometry;
using Sachssoft.Engine.Graphics.Paints;
using Sachssoft.Engine.Graphics.Cameras;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Batches and renders two-dimensional filled and stroked shape geometry.
/// </summary>
/// <remarks>
/// Public geometry APIs use Sasogine point and bounds types, while the
/// internal rendering implementation uses MonoGame vector and GPU types.
/// Coordinates, transforms, and stroke widths must be finite. Complex strokes
/// are unioned and triangulated to avoid internal alpha overdraw; their transformed
/// coordinates and widths must not exceed 1e12 in magnitude at six decimal digits
/// of clipping precision. Ordinary untransformed miter rectangle strokes use a direct ring mesh.
/// Depth-ordered modes keep each submitted shape and its paint geometry intact.
/// </remarks>
public sealed class ShapeBatch : IDisposable
{
    /// <summary>Threshold used to detect degenerate geometry and paint bounds.</summary>
    private const float Epsilon = 0.000001f;

    /// <summary>Initial capacity of the triangle index buffers.</summary>
    private const int InitialIndexCapacity = 512;

    /// <summary>Initial capacity of the vertex buffers.</summary>
    private const int InitialVertexCapacity = 256;

    /// <summary>Number of subdivisions used for round line caps.</summary>
    private const int RoundSegments = 12;

    /// <summary>Graphics device used to upload and draw shape geometry.</summary>
    private readonly GraphicsDevice _graphicsDevice;

    /// <summary>Paint associated with each submitted vertex.</summary>
    private readonly List<ShapePaint> _vertexPaints;

    /// <summary>Reusable draw commands for consecutive compatible paints.</summary>
    private readonly List<PaintCommand> _paintCommands;

    /// <summary>Reuses the contour collection submitted for one unioned stroke mesh.</summary>
    private readonly List<IReadOnlyList<Vector2>> _strokeContours = new();

    /// <summary>Reuses transformed centerline storage between stroke calls.</summary>
    private readonly List<List<Vector2>> _strokeBuffers = new();

    /// <summary>Reusable list of complete shape index ranges for depth ordering.</summary>
    private readonly List<ShapeEntry> _shapeEntries = [];

    /// <summary>CPU-side geometry vertices.</summary>
    private readonly List<ShapeVertex> _vertices;

    /// <summary>CPU-side triangle indices in submission order.</summary>
    private readonly List<int> _indices;

    /// <summary>White texture used as the default texture during paint rendering.</summary>
    private readonly Texture2D _whiteTexture;

    /// <summary>Paint used for the current geometry.</summary>
    private ShapePaint _paint = new SolidColorPaint(Color.White);

    /// <summary>Ordering mode of the active batch.</summary>
    private DrawBatchMode _batchMode;

    /// <summary>GPU buffer used to upload shape vertices.</summary>
    private DynamicVertexBuffer? _vertexBuffer;

    /// <summary>Camera used to render the active batch.</summary>
    private ICamera? _camera;

    /// <summary>Shader used to render the active batch.</summary>
    private IShader? _shader;

    /// <summary>GPU buffer used to upload triangle indices.</summary>
    private IndexBuffer? _indexBuffer;

    /// <summary>Reusable array containing vertices for GPU upload.</summary>
    private ShapeVertex[] _vertexUpload;

    /// <summary>Whether the batch is accepting shape submissions.</summary>
    private bool _begun;

    /// <summary>Whether paint application is deferred until the complete shape is available.</summary>
    private bool _deferPaintApplication;

    /// <summary>Whether the graphics resources have been disposed.</summary>
    private bool _disposed;

    /// <summary>Whether an outer shape submission is being generated.</summary>
    private bool _submissionActive;

    /// <summary>Sorting depth for subsequent shape submissions.</summary>
    private float _layerDepth;

    /// <summary>Depth captured at the start of the active shape.</summary>
    private float _submissionDepth;

    /// <summary>Index count before the active shape was submitted.</summary>
    private int _submissionIndexStart;

    /// <summary>Vertex count before the active shape was submitted.</summary>
    private int _submissionVertexStart;

    /// <summary>Reusable array containing indices in the selected rendering order.</summary>
    private int[] _indexUpload;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShapeBatch"/> class.
    /// </summary>
    /// <param name="graphicsDevice">
    /// The graphics device used to create and render GPU resources.
    /// </param>
    public ShapeBatch(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice =
            graphicsDevice ??
            throw new ArgumentNullException(nameof(graphicsDevice));

        _vertices =
            new List<ShapeVertex>(
                InitialVertexCapacity);

        _vertexPaints =
            new List<ShapePaint>(
                InitialVertexCapacity);

        _indices =
            new List<int>(
                InitialIndexCapacity);

        _paintCommands =
            new List<PaintCommand>();

        _whiteTexture =
            new Texture2D(
                _graphicsDevice,
                1,
                1);

        _whiteTexture.SetData(
            new[] { Color.White });

        _vertexUpload =
            new ShapeVertex[
                InitialVertexCapacity];

        _indexUpload =
            new int[
                InitialIndexCapacity];
    }

    /// <summary>
    /// Gets or sets the finite sorting depth for subsequent shapes; larger values are farther back.
    /// </summary>
    /// <remarks>Defaults to zero at the start of each batch. Does not change geometric positions.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The assigned depth is not finite.</exception>
    public float LayerDepth
    {
        get => _layerDepth;
        set
        {
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));

            _layerDepth = value;
        }
    }

    // =========================================================================
    // Begin / End
    // =========================================================================

    /// <summary>
    /// Begins collecting shapes for rendering.
    /// </summary>
    /// <param name="shader">
    /// The shader used to render the accumulated geometry.
    /// </param>
    /// <param name="camera">
    /// The camera used to render the accumulated geometry.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the batch has already been started.
    /// </exception>
    public void Begin(IShader shader, ICamera camera)
    {
        Begin(shader, camera, DrawBatchMode.Deferred);
    }

    /// <summary>Begins collecting shapes with the specified batching and ordering mode.</summary>
    /// <param name="shader">The shader used to render the accumulated geometry.</param>
    /// <param name="camera">The camera used to render the accumulated geometry.</param>
    /// <param name="batchMode">Ordering mode; defaults to deferred submission order.</param>
    /// <exception cref="InvalidOperationException">The batch has already been started.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The batching mode is not defined.</exception>
    public void Begin(IShader shader, ICamera camera, DrawBatchMode batchMode = DrawBatchMode.Deferred)
    {
        CheckDisposed();

        if (_begun)
            throw new InvalidOperationException(
                "ShapeBatch.Begin already called.");

        if (batchMode is not (DrawBatchMode.Deferred or DrawBatchMode.Immediate or
            DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
            throw new ArgumentOutOfRangeException(nameof(batchMode));

        _batchMode = batchMode;
        _layerDepth = 0f;
        _submissionActive = false;
        _shader =
            shader ??
            throw new ArgumentNullException(nameof(shader));

        _camera =
            camera ??
            throw new ArgumentNullException(nameof(camera));

        _vertices.Clear();
        _vertexPaints.Clear();
        _indices.Clear();
        _paintCommands.Clear();
        _shapeEntries.Clear();

        _begun = true;
    }

    /// <summary>
    /// Ends the batch and renders all accumulated geometry.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the batch has not been started.
    /// </exception>
    public void End()
    {
        CheckDisposed();

        if (!_begun)
            throw new InvalidOperationException(
                "ShapeBatch.Begin must be called first.");

        try
        {
            Flush();
        }
        finally
        {
            _vertices.Clear();
            _vertexPaints.Clear();
            _indices.Clear();
            _paintCommands.Clear();
            _shapeEntries.Clear();
            _submissionActive = false;

            _shader = null;
            _camera = null;

            _begun = false;
        }
    }

    // =========================================================================
    // Fill Rectangle
    // =========================================================================

    /// <summary>
    /// Adds a filled rectangle to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    public void AddFillRectangle(
        Bounds2 bounds)
    {
        AddFillRectangle(
            bounds,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a filled rectangle to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    public void AddFillRectangle(
        Bounds2 bounds,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidateBounds(bounds);

            int start =
                _vertices.Count;

            AddVertex(
                Vector2.Transform(
                    new Vector2(
                        bounds.Left,
                        bounds.Top),
                    transform),
                new Vector2(0f, 0f));

            AddVertex(
                Vector2.Transform(
                    new Vector2(
                        bounds.Right,
                        bounds.Top),
                    transform),
                new Vector2(1f, 0f));

            AddVertex(
                Vector2.Transform(
                    new Vector2(
                        bounds.Right,
                        bounds.Bottom),
                    transform),
                new Vector2(1f, 1f));

            AddVertex(
                Vector2.Transform(
                    new Vector2(
                        bounds.Left,
                        bounds.Bottom),
                    transform),
                new Vector2(0f, 1f));

            AddQuadIndices(start);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Stroke Rectangle
    // =========================================================================

    /// <summary>
    /// Adds the outline of a rectangle to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeRectangle(
        Bounds2 bounds,
        float thickness)
    {
        AddStrokeRectangle(
            bounds,
            thickness,
            LineJoin.Miter,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds the outline of a rectangle to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeRectangle(
        Bounds2 bounds,
        float thickness,
        LineJoin join)
    {
        AddStrokeRectangle(
            bounds,
            thickness,
            join,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds the outline of a rectangle to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeRectangle(
        Bounds2 bounds,
        float thickness,
        LineJoin join,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateStrokeSettings(thickness, join, LineCap.Butt, transform);
            ShapeStrokeGeometry.ValidateBounds(bounds);

            if (thickness <= 0 || bounds.Width == 0 || bounds.Height == 0) return;
            if (join == LineJoin.Miter && transform == Matrix.Identity)
            {
                Span<Vector2> vertices = stackalloc Vector2[8];
                Span<int> indices = stackalloc int[24];
                int count = ShapeStrokeGeometry.RectangleRing(bounds, thickness, vertices, indices, out int vertexCount);
                AppendMesh(vertices[..vertexCount], indices[..count]);
                return;
            }
            AddStrokeRectangle(bounds, thickness, CornerType.None, 0, join, transform);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Open Line
    // =========================================================================

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="start">
    /// The starting point of the line.
    /// </param>
    /// <param name="end">
    /// The ending point of the line.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        Point2 start,
        Point2 end,
        float thickness)
    {
        AddLine(
            start,
            end,
            thickness,
            LineCap.Butt,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="start">
    /// The starting point of the line.
    /// </param>
    /// <param name="end">
    /// The ending point of the line.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="cap">
    /// The line cap style used at open line endpoints.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        Point2 start,
        Point2 end,
        float thickness,
        LineCap cap)
    {
        AddLine(
            start,
            end,
            thickness,
            cap,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="start">
    /// The starting point of the line.
    /// </param>
    /// <param name="end">
    /// The ending point of the line.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="cap">
    /// The line cap style used at open line endpoints.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        Point2 start,
        Point2 end,
        float thickness,
        LineCap cap,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateStrokeSettings(thickness, LineJoin.Miter, cap, transform);
            ShapeStrokeGeometry.ValidatePoint(new Vector2(start.X, start.Y));
            ShapeStrokeGeometry.ValidatePoint(new Vector2(end.X, end.Y));


            if (thickness <= 0f)
                return;

            Vector2 a =
                Vector2.Transform(
                    new Vector2(start.X, start.Y),
                    transform);

            Vector2 b =
                Vector2.Transform(
                    new Vector2(end.X, end.Y),
                    transform);

            ShapeStrokeGeometry.ValidatePoint(a);
            ShapeStrokeGeometry.ValidatePoint(b);
            AddLineSegment(
                a,
                b,
                thickness,
                cap);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Open Polyline
    // =========================================================================

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        IReadOnlyList<Point2> points,
        float thickness)
    {
        AddLine(
            points,
            thickness,
            LineJoin.Miter,
            LineCap.Butt,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join)
    {
        AddLine(
            points,
            thickness,
            join,
            LineCap.Butt,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="cap">
    /// The line cap style used at open line endpoints.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join,
        LineCap cap)
    {
        AddLine(
            points,
            thickness,
            join,
            cap,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a line or polyline to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="cap">
    /// The line cap style used at open line endpoints.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddLine(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join,
        LineCap cap,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidateThickness(thickness);

            if (join is not (LineJoin.Miter or LineJoin.Bevel or LineJoin.Round)) throw new ArgumentOutOfRangeException(nameof(join));
            if (cap is not (LineCap.Butt or LineCap.Square or LineCap.Round)) throw new ArgumentOutOfRangeException(nameof(cap));

            if (points is null)
                throw new ArgumentNullException(nameof(points));

            if (points.Count < 2 || thickness <= 0f)
                return;

            if (points.Count == 2)
            {
                AddLine(
                    points[0],
                    points[1],
                    thickness,
                    cap,
                    transform);

                return;
            }

            AddOpenStroke(
                points,
                thickness,
                join,
                cap,
                transform);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Closed Polygon Stroke
    // =========================================================================

    /// <summary>
    /// Adds the outline of a polygon to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokePolygon(
        IReadOnlyList<Point2> points,
        float thickness)
    {
        AddStrokePolygon(
            points,
            thickness,
            LineJoin.Miter,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds the outline of a polygon to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokePolygon(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join)
    {
        AddStrokePolygon(
            points,
            thickness,
            join,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds the outline of a polygon to the batch.
    /// </summary>
    /// <param name="points">
    /// The points that define the line or polygon.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokePolygon(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidateThickness(thickness);

            if (join is not (LineJoin.Miter or LineJoin.Bevel or LineJoin.Round)) throw new ArgumentOutOfRangeException(nameof(join));

            if (points is null)
                throw new ArgumentNullException(nameof(points));

            if (points.Count < 3 || thickness <= 0f)
                return;

            AddClosedStroke(
                points,
                thickness,
                join,
                transform);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Fill Polygon
    // =========================================================================

    /// <summary>
    /// Adds a filled polygon to the batch.
    /// </summary>
    /// <param name="polygon">
    /// The polygon contours to render.
    /// </param>
    public void AddFillPolygon(
        IReadOnlyList<IReadOnlyList<Point2>> polygon)
    {
        AddFillPolygon(
            polygon,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a filled polygon to the batch.
    /// </summary>
    /// <param name="polygon">
    /// The polygon contours to render.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    public void AddFillPolygon(
        IReadOnlyList<IReadOnlyList<Point2>> polygon,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);

            ArgumentNullException.ThrowIfNull(polygon);

            if (polygon.Count == 0)
                return;

            var transformed = new List<IReadOnlyList<Vector2>>(polygon.Count);

            for (int i = 0; i < polygon.Count; i++)
            {
                IReadOnlyList<Point2>? contour = polygon[i];

                if (contour is null || contour.Count < 3)
                    continue;

                var points = new Vector2[contour.Count];

                for (int j = 0; j < contour.Count; j++)
                {
                    points[j] = Vector2.Transform(
                        contour[j],
                        transform);
                    ShapeStrokeGeometry.ValidatePoint(points[j]);
                }

                transformed.Add(points);
            }

            if (transformed.Count == 0)
                return;

            var result = PolygonOperations.Triangulate(
                transformed,
                new PolygonTriangulationOptions());

            if (result.Vertices.Count == 0 ||
                result.Indices.Count == 0)
            {
                return;
            }

            int offset = _vertices.Count;

            for (int i = 0; i < result.Vertices.Count; i++)
            {
                AddVertex(
                    result.Vertices[i],
                    Vector2.Zero);
            }

            for (int i = 0; i < result.Indices.Count; i++)
            {
                _indices.Add(
                    offset + result.Indices[i]);
            }
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>
    /// Adds a filled polygon to the batch.
    /// </summary>
    /// <param name="path">
    /// The path containing polygon geometry to render.
    /// </param>
    public void AddFillPolygon(
        Path path)
    {
        AddFillPolygon(
            path,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds a filled polygon to the batch.
    /// </summary>
    /// <param name="path">
    /// The path containing polygon geometry to render.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    public void AddFillPolygon(
        Path path,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);

            if (path is null)
                throw new ArgumentNullException(nameof(path));

            int polygonCount =
                path.GetPolygonCount();

            if (polygonCount == 0)
                return;

            var contours = new List<IReadOnlyList<Point2>>(polygonCount);

            for (int i = 0;
                 i < polygonCount;
                 i++)
            {
                var points = path.GetPolygonPoints(i);

                if (points.Length >= 3)
                    contours.Add(points);
            }

            if (contours.Count == 0)
                return;

            AddFillPolygonVectors(
                contours,
                transform);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>Triangulates transformed polygon contours and appends the resulting geometry.</summary>
    /// <param name="polygon">Polygon contours to triangulate.</param>
    /// <param name="transform">Transformation applied to contour coordinates.</param>
    private void AddFillPolygonVectors(
        IReadOnlyList<IReadOnlyList<Point2>> polygon,
        Matrix transform)
    {
        if (polygon.Count == 0)
            return;

        var transformed = new List<IReadOnlyList<Vector2>>(polygon.Count);

        for (int i = 0; i < polygon.Count; i++)
        {
            IReadOnlyList<Point2>? contour = polygon[i];

            if (contour is null || contour.Count < 3)
                continue;

            var points = new Vector2[contour.Count];

            for (int j = 0; j < contour.Count; j++)
            {
                points[j] = Vector2.Transform(
                    contour[j],
                    transform);
                ShapeStrokeGeometry.ValidatePoint(points[j]);
            }

            transformed.Add(points);
        }

        if (transformed.Count == 0)
            return;

        var result = PolygonOperations.Triangulate(
            transformed,
            new PolygonTriangulationOptions());

        if (result.Vertices.Count == 0 ||
            result.Indices.Count == 0)
        {
            return;
        }

        int offset = _vertices.Count;

        for (int i = 0; i < result.Vertices.Count; i++)
        {
            AddVertex(
                result.Vertices[i],
                Vector2.Zero);
        }

        for (int i = 0; i < result.Indices.Count; i++)
        {
            _indices.Add(
                offset + result.Indices[i]);
        }
    }

    // =========================================================================
    // Stroke Path
    // =========================================================================

    /// <summary>
    /// Adds the outline of a polygon to the batch.
    /// </summary>
    /// <param name="path">
    /// The path containing polygon geometry to render.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokePolygon(
        Path path,
        float thickness)
    {
        AddStrokePolygon(
            path,
            thickness,
            LineJoin.Miter,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds the outline of a polygon to the batch.
    /// </summary>
    /// <param name="path">
    /// The path containing polygon geometry to render.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokePolygon(
        Path path,
        float thickness,
        LineJoin join)
    {
        AddStrokePolygon(
            path,
            thickness,
            join,
            Matrix.Identity);
    }

    /// <summary>
    /// Adds the outline of a polygon to the batch.
    /// </summary>
    /// <param name="path">
    /// The path containing polygon geometry to render.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokePolygon(
        Path path,
        float thickness,
        LineJoin join,
        Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ArgumentNullException.ThrowIfNull(path);
            ValidateStrokeSettings(thickness, join, LineCap.Butt, transform);

            if (thickness <= 0) return;
            _strokeContours.Clear();

            for (int i = 0; i < path.GetPolygonCount(); i++)
            {
                var points = path.GetPolygonPoints(i);

                if (points.Length >= 3) _strokeContours.Add(PrepareStrokeContour(points, transform, i));
            }
            AppendStrokeMesh(ShapeStrokeGeometry.Stroke(_strokeContours, thickness, join, LineCap.Butt, true));
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Fill Ellipse
    // =========================================================================

    /// <summary>
    /// Adds a filled ellipse to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    public void AddFillEllipse(
        Bounds2 bounds,
        int segments = 32)
    {
        AddFillEllipse(
            bounds,
            Matrix.Identity,
            segments);
    }

    /// <summary>
    /// Adds a filled ellipse to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    public void AddFillEllipse(
        Bounds2 bounds,
        Matrix transform,
        int segments = 32)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidateBounds(bounds);

            ValidateSegments(segments);

            Point2 center =
                new Point2(
                    (bounds.Left + bounds.Right) * 0.5f,
                    (bounds.Top + bounds.Bottom) * 0.5f);

            Vector2 radius =
                new Vector2(
                    (bounds.Right - bounds.Left) * 0.5f,
                    (bounds.Bottom - bounds.Top) * 0.5f);

            AddFillEllipse(
                center,
                radius,
                transform,
                segments);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>
    /// Adds a filled ellipse to the batch.
    /// </summary>
    /// <param name="center">
    /// The center point of the ellipse.
    /// </param>
    /// <param name="radius">
    /// The horizontal and vertical radii of the ellipse.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    public void AddFillEllipse(
        Point2 center,
        Vector2 radius,
        int segments = 32)
    {
        AddFillEllipse(
            center,
            radius,
            Matrix.Identity,
            segments);
    }

    /// <summary>
    /// Adds a filled ellipse to the batch.
    /// </summary>
    /// <param name="center">
    /// The center point of the ellipse.
    /// </param>
    /// <param name="radius">
    /// The horizontal and vertical radii of the ellipse.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    public void AddFillEllipse(
        Point2 center,
        Vector2 radius,
        Matrix transform,
        int segments = 32)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidatePoint(new Vector2(center.X, center.Y));
            ShapeStrokeGeometry.ValidatePoint(radius);

            ValidateSegments(segments);

            Vector2 centerVector =
                new Vector2(
                    center.X,
                    center.Y);

            Vector2 transformedCenter =
                Vector2.Transform(
                    centerVector,
                    transform);

            int centerIndex =
                _vertices.Count;

            AddVertex(
                transformedCenter,
                new Vector2(
                    0.5f,
                    0.5f));

            int first =
                _vertices.Count;

            float step =
                MathF.Tau / segments;

            for (int i = 0;
                 i < segments;
                 i++)
            {
                float angle =
                    step * i;

                float cos =
                    MathF.Cos(angle);

                float sin =
                    MathF.Sin(angle);

                Vector2 point =
                    centerVector +
                    new Vector2(
                        cos * radius.X,
                        sin * radius.Y);

                AddVertex(
                    Vector2.Transform(
                        point,
                        transform),
                    new Vector2(
                        0.5f + cos * 0.5f,
                        0.5f + sin * 0.5f));
            }

            for (int i = 0;
                 i < segments;
                 i++)
            {
                int current =
                    first + i;

                int next =
                    first +
                    ((i + 1) % segments);

                _indices.Add(centerIndex);
                _indices.Add(current);
                _indices.Add(next);
            }
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Stroke Ellipse
    // =========================================================================

    /// <summary>
    /// Adds the outline of an ellipse to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeEllipse(
        Bounds2 bounds,
        float thickness,
        int segments = 32)
    {
        AddStrokeEllipse(
            bounds,
            thickness,
            LineJoin.Round,
            Matrix.Identity,
            segments);
    }

    /// <summary>
    /// Adds the outline of an ellipse to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeEllipse(
        Bounds2 bounds,
        float thickness,
        LineJoin join,
        int segments = 32)
    {
        AddStrokeEllipse(
            bounds,
            thickness,
            join,
            Matrix.Identity,
            segments);
    }

    /// <summary>
    /// Adds the outline of an ellipse to the batch.
    /// </summary>
    /// <param name="bounds">
    /// The bounds of the shape.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeEllipse(
        Bounds2 bounds,
        float thickness,
        LineJoin join,
        Matrix transform,
        int segments = 32)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidateBounds(bounds);
            ShapeStrokeGeometry.ValidateThickness(thickness);

            if (join is not (LineJoin.Miter or LineJoin.Bevel or LineJoin.Round)) throw new ArgumentOutOfRangeException(nameof(join));

            if (thickness <= 0f)
                return;

            ValidateSegments(segments);

            Point2 center =
                new Point2(
                    (bounds.Left + bounds.Right) * 0.5f,
                    (bounds.Top + bounds.Bottom) * 0.5f);

            Vector2 radius =
                new Vector2(
                    (bounds.Right - bounds.Left) * 0.5f,
                    (bounds.Bottom - bounds.Top) * 0.5f);

            AddStrokeEllipse(
                center,
                radius,
                thickness,
                join,
                transform,
                segments);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>
    /// Adds the outline of an ellipse to the batch.
    /// </summary>
    /// <param name="center">
    /// The center point of the ellipse.
    /// </param>
    /// <param name="radius">
    /// The horizontal and vertical radii of the ellipse.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeEllipse(
        Point2 center,
        Vector2 radius,
        float thickness,
        int segments = 32)
    {
        AddStrokeEllipse(
            center,
            radius,
            thickness,
            LineJoin.Round,
            Matrix.Identity,
            segments);
    }

    /// <summary>
    /// Adds the outline of an ellipse to the batch.
    /// </summary>
    /// <param name="center">
    /// The center point of the ellipse.
    /// </param>
    /// <param name="radius">
    /// The horizontal and vertical radii of the ellipse.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeEllipse(
        Point2 center,
        Vector2 radius,
        float thickness,
        LineJoin join,
        int segments = 32)
    {
        AddStrokeEllipse(
            center,
            radius,
            thickness,
            join,
            Matrix.Identity,
            segments);
    }

    /// <summary>
    /// Adds the outline of an ellipse to the batch.
    /// </summary>
    /// <param name="center">
    /// The center point of the ellipse.
    /// </param>
    /// <param name="radius">
    /// The horizontal and vertical radii of the ellipse.
    /// </param>
    /// <param name="thickness">
    /// The stroke thickness.
    /// </param>
    /// <param name="join">
    /// The line join style used between connected segments.
    /// </param>
    /// <param name="transform">
    /// The transformation applied to the geometry.
    /// </param>
    /// <param name="segments">
    /// The number of segments used to approximate the ellipse.
    /// </param>
    /// <remarks>
    /// Non-positive thickness values do not add geometry.
    /// </remarks>
    public void AddStrokeEllipse(
        Point2 center,
        Vector2 radius,
        float thickness,
        LineJoin join,
        Matrix transform,
        int segments = 32)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ValidateShapeTransform(transform);
            ShapeStrokeGeometry.ValidateThickness(thickness);
            ShapeStrokeGeometry.ValidatePoint(new Vector2(center.X, center.Y));
            ShapeStrokeGeometry.ValidatePoint(radius);

            if (join is not (LineJoin.Miter or LineJoin.Bevel or LineJoin.Round)) throw new ArgumentOutOfRangeException(nameof(join));

            if (thickness <= 0f)
                return;

            ValidateSegments(segments);

            AddEllipseStroke(
                new Vector2(center.X, center.Y),
                radius,
                thickness,
                transform,
                segments);
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    // =========================================================================
    // Fast Line Segment
    // =========================================================================

    /// <summary>Appends a line segment and its selected endpoint caps.</summary>
    /// <param name="start">Transformed starting point.</param>
    /// <param name="end">Transformed ending point.</param>
    /// <param name="thickness">Stroke width.</param>
    /// <param name="cap">Endpoint cap style.</param>
    private void AddLineSegment(
        Vector2 start,
        Vector2 end,
        float thickness,
        LineCap cap)
    {
        Vector2 direction =
            end - start;

        float lengthSquared =
            direction.LengthSquared();

        if (lengthSquared <= Epsilon)
            return;

        direction /=
            MathF.Sqrt(lengthSquared);

        Vector2 normal =
            new Vector2(
                -direction.Y,
                direction.X);

        float halfThickness =
            thickness * 0.5f;

        int index =
            _vertices.Count;

        AddVertex(
            start +
            normal * halfThickness,
            Vector2.Zero);

        AddVertex(
            end +
            normal * halfThickness,
            Vector2.Zero);

        AddVertex(
            end -
            normal * halfThickness,
            Vector2.Zero);

        AddVertex(
            start -
            normal * halfThickness,
            Vector2.Zero);

        AddQuadIndices(index);

        if (cap == LineCap.Square)
        {
            AddSquareStartCap(
                start,
                direction,
                normal,
                halfThickness);

            AddSquareEndCap(
                end,
                direction,
                normal,
                halfThickness);
        }
        else if (cap == LineCap.Round)
        {
            AddRoundCap(
                start,
                -direction,
                halfThickness);

            AddRoundCap(
                end,
                direction,
                halfThickness);
        }
    }

    // =========================================================================
    // Open Stroke
    // =========================================================================

    /// <summary>Appends a unioned open stroke mesh.</summary>
    /// <param name="points">Centerline points.</param>
    /// <param name="thickness">Stroke width.</param>
    /// <param name="join">Segment join style.</param>
    /// <param name="cap">Endpoint cap style.</param>
    /// <param name="transform">Centerline transformation.</param>
    private void AddOpenStroke(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join,
        LineCap cap,
        Matrix transform)
    {
        ValidateStrokeSettings(thickness, join, cap, transform);
        _strokeContours.Clear();
        _strokeContours.Add(PrepareStrokeContour(points, transform, 0));
        AppendStrokeMesh(ShapeStrokeGeometry.Stroke(_strokeContours, thickness, join, cap, false));
    }

    // =========================================================================
    // Closed Stroke
    // =========================================================================

    /// <summary>Appends a unioned closed stroke mesh.</summary>
    /// <param name="points">Closed contour points.</param>
    /// <param name="thickness">Stroke width.</param>
    /// <param name="join">Segment join style.</param>
    /// <param name="transform">Contour transformation.</param>
    private void AddClosedStroke(
        IReadOnlyList<Point2> points,
        float thickness,
        LineJoin join,
        Matrix transform)
    {
        ValidateStrokeSettings(thickness, join, LineCap.Butt, transform);
        _strokeContours.Clear();
        _strokeContours.Add(PrepareStrokeContour(points, transform, 0));
        AppendStrokeMesh(ShapeStrokeGeometry.Stroke(_strokeContours, thickness, join, LineCap.Butt, true));
    }

    // =========================================================================
    // Caps
    // =========================================================================

    /// <summary>Appends the square cap at the beginning of a line.</summary>
    /// <param name="position">Starting endpoint.</param>
    /// <param name="direction">Normalized line direction.</param>
    /// <param name="normal">Perpendicular line normal.</param>
    /// <param name="halfThickness">Half the stroke width.</param>
    private void AddSquareStartCap(
        Vector2 position,
        Vector2 direction,
        Vector2 normal,
        float halfThickness)
    {
        Vector2 extension =
            -direction * halfThickness;

        int index =
            _vertices.Count;

        AddVertex(
            position +
            normal * halfThickness +
            extension,
            Vector2.Zero);

        AddVertex(
            position +
            normal * halfThickness,
            Vector2.Zero);

        AddVertex(
            position -
            normal * halfThickness,
            Vector2.Zero);

        AddVertex(
            position -
            normal * halfThickness +
            extension,
            Vector2.Zero);

        AddQuadIndices(index);
    }

    /// <summary>Appends the square cap at the end of a line.</summary>
    /// <param name="position">Ending endpoint.</param>
    /// <param name="direction">Normalized line direction.</param>
    /// <param name="normal">Perpendicular line normal.</param>
    /// <param name="halfThickness">Half the stroke width.</param>
    private void AddSquareEndCap(
        Vector2 position,
        Vector2 direction,
        Vector2 normal,
        float halfThickness)
    {
        Vector2 extension =
            direction * halfThickness;

        int index =
            _vertices.Count;

        AddVertex(
            position +
            normal * halfThickness,
            Vector2.Zero);

        AddVertex(
            position +
            normal * halfThickness +
            extension,
            Vector2.Zero);

        AddVertex(
            position -
            normal * halfThickness +
            extension,
            Vector2.Zero);

        AddVertex(
            position -
            normal * halfThickness,
            Vector2.Zero);

        AddQuadIndices(index);
    }

    /// <summary>Appends a semicircular line cap.</summary>
    /// <param name="position">Endpoint of the line.</param>
    /// <param name="direction">Outward cap direction.</param>
    /// <param name="radius">Radius of the cap.</param>
    private void AddRoundCap(
        Vector2 position,
        Vector2 direction,
        float radius)
    {
        float startAngle =
            MathF.Atan2(
                direction.Y,
                direction.X) -
            MathF.PI * 0.5f;

        int center =
            AddStrokeVertex(position);

        int previous =
            AddStrokeVertex(
                position +
                new Vector2(
                    MathF.Cos(startAngle),
                    MathF.Sin(startAngle)) *
                radius);

        for (int i = 1;
             i <= RoundSegments;
             i++)
        {
            float angle =
                startAngle +
                MathF.PI *
                i / RoundSegments;

            Vector2 point =
                position +
                new Vector2(
                    MathF.Cos(angle),
                    MathF.Sin(angle)) *
                radius;

            int current =
                AddStrokeVertex(point);

            _indices.Add(center);
            _indices.Add(previous);
            _indices.Add(current);

            previous = current;
        }
    }

    // =========================================================================
    // Fast Ellipse Stroke
    // =========================================================================

    /// <summary>Appends a ring mesh for an ellipse stroke.</summary>
    /// <param name="center">Local ellipse center.</param>
    /// <param name="radius">Ellipse radii.</param>
    /// <param name="thickness">Stroke width.</param>
    /// <param name="transform">Transformation applied to the generated points.</param>
    /// <param name="segments">Number of ring subdivisions.</param>
    private void AddEllipseStroke(
        Vector2 center,
        Vector2 radius,
        float thickness,
        Matrix transform,
        int segments)
    {
        float halfThickness =
            thickness * 0.5f;

        Vector2 innerRadius =
            new Vector2(
                MathF.Max(
                    0f,
                    MathF.Abs(radius.X) -
                    halfThickness),

                MathF.Max(
                    0f,
                    MathF.Abs(radius.Y) -
                    halfThickness));

        Vector2 outerRadius =
            new Vector2(
                MathF.Abs(radius.X) +
                halfThickness,

                MathF.Abs(radius.Y) +
                halfThickness);

        int start =
            _vertices.Count;

        float step =
            MathF.Tau / segments;

        for (int i = 0;
             i < segments;
             i++)
        {
            float angle =
                step * i;

            float cos =
                MathF.Cos(angle);

            float sin =
                MathF.Sin(angle);

            Vector2 outer =
                center +
                new Vector2(
                    cos * outerRadius.X,
                    sin * outerRadius.Y);

            Vector2 inner =
                center +
                new Vector2(
                    cos * innerRadius.X,
                    sin * innerRadius.Y);

            AddVertex(
                Vector2.Transform(
                    outer,
                    transform),
                Vector2.Zero);

            AddVertex(
                Vector2.Transform(
                    inner,
                    transform),
                Vector2.Zero);
        }

        for (int i = 0;
             i < segments;
             i++)
        {
            int current =
                start + i * 2;

            int next =
                start +
                ((i + 1) % segments) * 2;

            _indices.Add(current);
            _indices.Add(next);
            _indices.Add(current + 1);

            _indices.Add(next);
            _indices.Add(next + 1);
            _indices.Add(current + 1);
        }
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    /// <summary>Transforms a collection of Sasogine points.</summary>
    /// <param name="points">Source points.</param>
    /// <param name="transform">Matrix applied to each point.</param>
    /// <returns>The transformed points.</returns>
    private static IReadOnlyList<Point2> TransformPoints(
        IReadOnlyList<Point2> points,
        Matrix transform)
    {
        var result = new Point2[points.Count];

        for (int i = 0; i < points.Count; i++)
        {
            result[i] =
                Vector2.Transform(
                    new Vector2(
                        points[i].X,
                        points[i].Y),
                    transform).ToPoint2();
        }

        return result;
    }

    /// <summary>Transforms a collection of vectors.</summary>
    /// <param name="points">Source positions.</param>
    /// <param name="transform">Matrix applied to each position.</param>
    /// <returns>The transformed positions.</returns>
    private static IReadOnlyList<Vector2> TransformPoints(
        IReadOnlyList<Vector2> points,
        Matrix transform)
    {
        var result =
            new Vector2[points.Count];

        for (int i = 0;
             i < points.Count;
             i++)
        {
            result[i] =
                Vector2.Transform(
                    points[i],
                    transform);
        }

        return result;
    }

    /// <summary>Rejects ellipse subdivisions insufficient to create a polygon.</summary>
    /// <param name="segments">Number of subdivisions.</param>
    private static void ValidateSegments(
        int segments)
    {
        if (segments < 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(segments),
                "Ellipse must contain at least 3 segments.");
        }
    }

    // =========================================================================
    // Paint / Pen overloads
    // =========================================================================

    /// <summary>
    /// Adds a filled rectangle using the specified paint.
    /// </summary>
    /// <param name="bounds">The rectangle bounds.</param>
    /// <param name="paint">The paint used to fill the rectangle.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddFillRectangle(
        Bounds2 bounds,
        ShapePaint paint,
        Matrix transform) =>
        WithPaint(
            paint,
            transform,
            () => AddFillRectangle(bounds, transform));

    /// <summary>
    /// Adds a filled rectangle using the specified paint.
    /// </summary>
    /// <param name="bounds">The rectangle bounds.</param>
    /// <param name="paint">The paint used to fill the rectangle.</param>
    public void AddFillRectangle(
        Bounds2 bounds,
        ShapePaint paint) =>
        AddFillRectangle(
            bounds,
            paint,
            Matrix.Identity);

    /// <summary>
    /// Adds a filled polygon using the specified paint.
    /// </summary>
    /// <param name="polygon">The polygon contours to render.</param>
    /// <param name="paint">The paint used to fill the polygon.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddFillPolygon(
        IReadOnlyList<IReadOnlyList<Point2>> polygon,
        ShapePaint paint,
        Matrix transform) =>
        WithPaint(
            paint,
            transform,
            () => AddFillPolygon(polygon, transform));

    /// <summary>
    /// Adds a filled polygon using the specified paint.
    /// </summary>
    /// <param name="polygon">The polygon contours to render.</param>
    /// <param name="paint">The paint used to fill the polygon.</param>
    public void AddFillPolygon(
        IReadOnlyList<IReadOnlyList<Point2>> polygon,
        ShapePaint paint) =>
        AddFillPolygon(
            polygon,
            paint,
            Matrix.Identity);

    /// <summary>
    /// Adds filled path geometry using the specified paint.
    /// </summary>
    /// <param name="path">The path containing polygon geometry to render.</param>
    /// <param name="paint">The paint used to fill the path.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddFillPolygon(
        Path path,
        ShapePaint paint,
        Matrix transform) =>
        WithPaint(
            paint,
            transform,
            () => AddFillPolygon(path, transform));

    /// <summary>
    /// Adds filled path geometry using the specified paint.
    /// </summary>
    /// <param name="path">The path containing polygon geometry to render.</param>
    /// <param name="paint">The paint used to fill the path.</param>
    public void AddFillPolygon(
        Path path,
        ShapePaint paint) =>
        AddFillPolygon(
            path,
            paint,
            Matrix.Identity);

    /// <summary>
    /// Adds a filled ellipse using the specified paint.
    /// </summary>
    /// <param name="bounds">The ellipse bounds.</param>
    /// <param name="paint">The paint used to fill the ellipse.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddFillEllipse(
        Bounds2 bounds,
        ShapePaint paint,
        Matrix transform,
        int segments = 32) =>
        WithPaint(
            paint,
            transform,
            () => AddFillEllipse(
                bounds,
                transform,
                segments));

    /// <summary>
    /// Adds a filled ellipse using the specified paint.
    /// </summary>
    /// <param name="bounds">The ellipse bounds.</param>
    /// <param name="paint">The paint used to fill the ellipse.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddFillEllipse(
        Bounds2 bounds,
        ShapePaint paint,
        int segments = 32) =>
        AddFillEllipse(
            bounds,
            paint,
            Matrix.Identity,
            segments);

    /// <summary>
    /// Adds a filled ellipse using the specified paint.
    /// </summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radius">The horizontal and vertical radii.</param>
    /// <param name="paint">The paint used to fill the ellipse.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddFillEllipse(
        Point2 center,
        Vector2 radius,
        ShapePaint paint,
        Matrix transform,
        int segments = 32) =>
        WithPaint(
            paint,
            transform,
            () => AddFillEllipse(
                center,
                radius,
                transform,
                segments));

    /// <summary>
    /// Adds a filled ellipse using the specified paint.
    /// </summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radius">The horizontal and vertical radii.</param>
    /// <param name="paint">The paint used to fill the ellipse.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddFillEllipse(
        Point2 center,
        Vector2 radius,
        ShapePaint paint,
        int segments = 32) =>
        AddFillEllipse(
            center,
            radius,
            paint,
            Matrix.Identity,
            segments);

    /// <summary>
    /// Adds a stroked rectangle using the specified pen.
    /// </summary>
    /// <param name="bounds">The rectangle bounds.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddStrokeRectangle(
        Bounds2 bounds,
        Pen pen,
        Matrix transform)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddStrokeRectangle(
                bounds,
                pen.Thickness,
                pen.Join,
                transform));
    }

    /// <summary>
    /// Adds a stroked rectangle using the specified pen.
    /// </summary>
    /// <param name="bounds">The rectangle bounds.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    public void AddStrokeRectangle(
        Bounds2 bounds,
        Pen pen) =>
        AddStrokeRectangle(
            bounds,
            pen,
            Matrix.Identity);

    /// <summary>
    /// Adds a line segment using the specified pen.
    /// </summary>
    /// <param name="start">The line start point.</param>
    /// <param name="end">The line end point.</param>
    /// <param name="pen">The pen used to render the line.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddLine(
        Point2 start,
        Point2 end,
        Pen pen,
        Matrix transform)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddLine(
                start,
                end,
                pen.Thickness,
                pen.Cap,
                transform));
    }

    /// <summary>
    /// Adds a line segment using the specified pen.
    /// </summary>
    /// <param name="start">The line start point.</param>
    /// <param name="end">The line end point.</param>
    /// <param name="pen">The pen used to render the line.</param>
    public void AddLine(
        Point2 start,
        Point2 end,
        Pen pen) =>
        AddLine(
            start,
            end,
            pen,
            Matrix.Identity);

    /// <summary>
    /// Adds an open polyline using the specified pen.
    /// </summary>
    /// <param name="points">The points that define the line.</param>
    /// <param name="pen">The pen used to render the line.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddLine(
        IReadOnlyList<Point2> points,
        Pen pen,
        Matrix transform)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddLine(
                points,
                pen.Thickness,
                pen.Join,
                pen.Cap,
                transform));
    }

    /// <summary>
    /// Adds an open polyline using the specified pen.
    /// </summary>
    /// <param name="points">The points that define the line.</param>
    /// <param name="pen">The pen used to render the line.</param>
    public void AddLine(
        IReadOnlyList<Point2> points,
        Pen pen) =>
        AddLine(
            points,
            pen,
            Matrix.Identity);

    /// <summary>
    /// Adds a closed polygon stroke using the specified pen.
    /// </summary>
    /// <param name="points">The polygon points.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddStrokePolygon(
        IReadOnlyList<Point2> points,
        Pen pen,
        Matrix transform)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddStrokePolygon(
                points,
                pen.Thickness,
                pen.Join,
                transform));
    }

    /// <summary>
    /// Adds a closed polygon stroke using the specified pen.
    /// </summary>
    /// <param name="points">The polygon points.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    public void AddStrokePolygon(
        IReadOnlyList<Point2> points,
        Pen pen) =>
        AddStrokePolygon(
            points,
            pen,
            Matrix.Identity);

    /// <summary>
    /// Adds a path stroke using the specified pen.
    /// </summary>
    /// <param name="path">The path containing polygon geometry to stroke.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    public void AddStrokePolygon(
        Path path,
        Pen pen,
        Matrix transform)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddStrokePolygon(
                path,
                pen.Thickness,
                pen.Join,
                transform));
    }

    /// <summary>
    /// Adds a path stroke using the specified pen.
    /// </summary>
    /// <param name="path">The path containing polygon geometry to stroke.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    public void AddStrokePolygon(
        Path path,
        Pen pen) =>
        AddStrokePolygon(
            path,
            pen,
            Matrix.Identity);

    /// <summary>
    /// Adds an ellipse stroke using the specified pen.
    /// </summary>
    /// <param name="bounds">The ellipse bounds.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddStrokeEllipse(
        Bounds2 bounds,
        Pen pen,
        Matrix transform,
        int segments = 32)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddStrokeEllipse(
                bounds,
                pen.Thickness,
                pen.Join,
                transform,
                segments));
    }

    /// <summary>
    /// Adds an ellipse stroke using the specified pen.
    /// </summary>
    /// <param name="bounds">The ellipse bounds.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddStrokeEllipse(
        Bounds2 bounds,
        Pen pen,
        int segments = 32) =>
        AddStrokeEllipse(
            bounds,
            pen,
            Matrix.Identity,
            segments);

    /// <summary>
    /// Adds an ellipse stroke using the specified pen.
    /// </summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radius">The horizontal and vertical radii.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="transform">The transformation applied to the geometry.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddStrokeEllipse(
        Point2 center,
        Vector2 radius,
        Pen pen,
        Matrix transform,
        int segments = 32)
    {
        ArgumentNullException.ThrowIfNull(pen);

        WithPaint(
            pen.ShapePaint,
            transform,
            () => AddStrokeEllipse(
                center,
                radius,
                pen.Thickness,
                pen.Join,
                transform,
                segments));
    }

    /// <summary>
    /// Adds an ellipse stroke using the specified pen.
    /// </summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radius">The horizontal and vertical radii.</param>
    /// <param name="pen">The pen used to render the stroke.</param>
    /// <param name="segments">The number of segments used to approximate the ellipse.</param>
    public void AddStrokeEllipse(
        Point2 center,
        Vector2 radius,
        Pen pen,
        int segments = 32) =>
        AddStrokeEllipse(
            center,
            radius,
            pen,
            Matrix.Identity,
            segments);

    /// <summary>Adds a filled rectangle with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    public void AddFillRectangle(Bounds2 bounds, CornerType cornerType, float cornerSize) =>
        AddFillRectangle(bounds, cornerType, cornerSize, Matrix.Identity);

    /// <summary>Adds a transformed filled rectangle with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    /// <param name="transform">The finite transformation applied to the rectangle contour.</param>
    public void AddFillRectangle(Bounds2 bounds, CornerType cornerType, float cornerSize, Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ShapeStrokeGeometry.ValidateBounds(bounds);
            ValidateShapeTransform(transform);
            Span<Vector2> points = stackalloc Vector2[ShapeStrokeGeometry.RectangleCapacity];
            int count = ShapeStrokeGeometry.RectangleContour(bounds, cornerType, cornerSize, points);

            if (count < 3) return;
            for (int i = 0; i < count; i++) ShapeStrokeGeometry.ValidatePoint(Vector2.Transform(points[i], transform));
            int start = _vertices.Count;
            float left = MathF.Min(bounds.Left, bounds.Right), top = MathF.Min(bounds.Top, bounds.Bottom);
            float width = MathF.Abs(bounds.Width), height = MathF.Abs(bounds.Height);

            for (int i = 0; i < count; i++)
                AddVertex(Vector2.Transform(points[i], transform), new Vector2((points[i].X - left) / width, (points[i].Y - top) / height));
            for (int i = 1; i < count - 1; i++)
            {
                _indices.Add(start); _indices.Add(start + i); _indices.Add(start + i + 1);
            }
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>Adds a paint-filled rectangle with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="paint">The fill paint.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    public void AddFillRectangle(Bounds2 bounds, ShapePaint paint, CornerType cornerType, float cornerSize) =>
        AddFillRectangle(bounds, paint, cornerType, cornerSize, Matrix.Identity);

    /// <summary>Adds a transformed paint-filled rectangle with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="paint">The fill paint.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    /// <param name="transform">The finite transformation applied to the rectangle contour.</param>
    public void AddFillRectangle(Bounds2 bounds, ShapePaint paint, CornerType cornerType, float cornerSize, Matrix transform) =>
        WithPaint(paint, transform, () => AddFillRectangle(bounds, cornerType, cornerSize, transform));

    /// <summary>Adds a centered rectangle outline with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="thickness">The finite centered stroke width in transformed coordinates; non-positive values add no geometry.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    public void AddStrokeRectangle(Bounds2 bounds, float thickness, CornerType cornerType, float cornerSize) =>
        AddStrokeRectangle(bounds, thickness, cornerType, cornerSize, LineJoin.Miter, Matrix.Identity);

    /// <summary>Adds a rectangle outline with independent geometric corners and stroke joins.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="thickness">The finite centered stroke width; non-positive values add no geometry.</param>
    /// <param name="cornerType">The geometric corner treatment.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent, clamped to half the smaller dimension.</param>
    /// <param name="join">The join used on the generated corner contour.</param>
    public void AddStrokeRectangle(Bounds2 bounds, float thickness, CornerType cornerType, float cornerSize, LineJoin join) =>
        AddStrokeRectangle(bounds, thickness, cornerType, cornerSize, join, Matrix.Identity);

    /// <summary>Adds a transformed rectangle outline with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="thickness">The finite centered stroke width in transformed coordinates; non-positive values add no geometry.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    /// <param name="transform">The finite transformation applied to the rectangle contour.</param>
    public void AddStrokeRectangle(Bounds2 bounds, float thickness, CornerType cornerType, float cornerSize, Matrix transform) =>
        AddStrokeRectangle(bounds, thickness, cornerType, cornerSize, LineJoin.Miter, transform);

    /// <summary>Adds a transformed rectangle outline with independent corner and join settings.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="thickness">The finite centered stroke width in transformed coordinates; non-positive values add no geometry.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    /// <param name="join">The join used on the generated corner contour.</param>
    /// <param name="transform">The finite transformation applied to the rectangle contour.</param>
    /// <remarks>Corner size is measured before transformation; thickness is measured after transformation, matching existing rectangle strokes.</remarks>
    public void AddStrokeRectangle(Bounds2 bounds, float thickness, CornerType cornerType, float cornerSize, LineJoin join, Matrix transform)
    {
        CheckBegin();

        bool ownsSubmission = BeginSubmission();

        try
        {
            ShapeStrokeGeometry.ValidateBounds(bounds);
            ValidateStrokeSettings(thickness, join, LineCap.Butt, transform);
            Span<Vector2> points = stackalloc Vector2[ShapeStrokeGeometry.RectangleCapacity];
            int count = ShapeStrokeGeometry.RectangleContour(bounds, cornerType, cornerSize, points);

            if (count < 3 || thickness <= 0) return;
            if ((cornerType == CornerType.None || cornerSize == 0) && join == LineJoin.Miter && transform == Matrix.Identity)
            {
                Span<Vector2> vertices = stackalloc Vector2[8];
                Span<int> indices = stackalloc int[24];
                int indexCount = ShapeStrokeGeometry.RectangleRing(bounds, thickness, vertices, indices, out int vertexCount);
                AppendMesh(vertices[..vertexCount], indices[..indexCount]);
                return;
            }
            var contour = GetStrokeBuffer(0);

            for (int i = 0; i < count; i++)
            {
                Vector2 point = Vector2.Transform(points[i], transform);
                ShapeStrokeGeometry.ValidatePoint(point);
                contour.Add(point);
            }
            _strokeContours.Clear();
            _strokeContours.Add(contour);
            AppendStrokeMesh(ShapeStrokeGeometry.Stroke(_strokeContours, thickness, join, LineCap.Butt, true));
        }
        catch
        {
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>Adds a pen-stroked rectangle with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="pen">The stroke paint, thickness, and join settings.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    public void AddStrokeRectangle(Bounds2 bounds, Pen pen, CornerType cornerType, float cornerSize) =>
        AddStrokeRectangle(bounds, pen, cornerType, cornerSize, Matrix.Identity);

    /// <summary>Adds a transformed pen-stroked rectangle with explicit geometric corners.</summary>
    /// <param name="bounds">The local rectangle bounds.</param>
    /// <param name="pen">The stroke paint, thickness, and join settings.</param>
    /// <param name="cornerType">The geometric corner treatment, independent of the stroke join.</param>
    /// <param name="cornerSize">The local radius or diagonal-cut extent; clamped to half the smaller dimension.</param>
    /// <param name="transform">The finite transformation applied to the rectangle contour.</param>
    public void AddStrokeRectangle(Bounds2 bounds, Pen pen, CornerType cornerType, float cornerSize, Matrix transform)
    {
        ArgumentNullException.ThrowIfNull(pen);
        WithPaint(pen.ShapePaint, transform, () => AddStrokeRectangle(bounds, pen.Thickness, cornerType, cornerSize, pen.Join, transform));
    }

    /// <summary>Validates finite transforms before geometry is appended.</summary>
    /// <param name="transform">The shape transformation.</param>
    private static void ValidateShapeTransform(Matrix transform)
    {
        if (!IsFinite(transform)) throw new ArgumentOutOfRangeException(nameof(transform));
    }

    /// <summary>Validates stroke options independently of the number of usable segments.</summary>
    /// <param name="thickness">The stroke width.</param>
    /// <param name="join">The segment join.</param>
    /// <param name="cap">The open endpoint shape.</param>
    /// <param name="transform">The shape transformation.</param>
    private static void ValidateStrokeSettings(float thickness, LineJoin join, LineCap cap, Matrix transform)
    {
        ShapeStrokeGeometry.ValidateThickness(thickness);
        ValidateShapeTransform(transform);

        if (join is not (LineJoin.Miter or LineJoin.Bevel or LineJoin.Round)) throw new ArgumentOutOfRangeException(nameof(join));
        if (cap is not (LineCap.Butt or LineCap.Square or LineCap.Round)) throw new ArgumentOutOfRangeException(nameof(cap));
    }

    /// <summary>Clears and reuses one transformed contour buffer.</summary>
    /// <param name="index">The contour slot to use.</param>
    /// <returns>The reusable empty contour.</returns>
    private List<Vector2> GetStrokeBuffer(int index)
    {
        while (_strokeBuffers.Count <= index) _strokeBuffers.Add(new List<Vector2>());
        var result = _strokeBuffers[index];
        result.Clear();
        return result;
    }

    /// <summary>Copies a transformed centerline without allocating a new array for each draw.</summary>
    /// <param name="points">The source points.</param>
    /// <param name="transform">The source transformation.</param>
    /// <param name="index">The reusable contour slot.</param>
    /// <returns>The finite transformed centerline.</returns>
    private List<Vector2> PrepareStrokeContour(IReadOnlyList<Point2> points, Matrix transform, int index)
    {
        var result = GetStrokeBuffer(index);

        for (int i = 0; i < points.Count; i++)
        {
            ShapeStrokeGeometry.ValidatePoint(new Vector2(points[i].X, points[i].Y));
            Vector2 point = Vector2.Transform(points[i], transform);
            ShapeStrokeGeometry.ValidatePoint(point);
            result.Add(point);
        }
        return result;
    }

    /// <summary>Appends a fully computed, non-overlapping stroke mesh.</summary>
    /// <param name="mesh">The triangulated stroke region.</param>
    private void AppendStrokeMesh(PolygonTriangulationResult mesh)
    {
        int start = _vertices.Count;

        for (int i = 0; i < mesh.Vertices.Count; i++) AddVertex(mesh.Vertices[i], Vector2.Zero);
        for (int i = 0; i < mesh.Indices.Count; i++) _indices.Add(start + mesh.Indices[i]);
    }

    /// <summary>Appends a small stack-allocated mesh after all points have been validated.</summary>
    /// <param name="vertices">The mesh vertices.</param>
    /// <param name="indices">Triangle indices relative to these vertices.</param>
    private void AppendMesh(ReadOnlySpan<Vector2> vertices, ReadOnlySpan<int> indices)
    {
        int start = _vertices.Count;

        foreach (Vector2 point in vertices) AddVertex(point, Vector2.Zero);
        foreach (int index in indices) _indices.Add(start + index);
    }

    /// <summary>Generates geometry and applies its paint over the complete shape, restoring the previous paint state.</summary>
    /// <param name="paint">Paint used by the shape.</param>
    /// <param name="transform">Shape transformation for local paint coordinates.</param>
    /// <param name="action">Geometry generation operation.</param>
    private void WithPaint(
        ShapePaint paint,
        Matrix transform,
        Action action)
    {
        ArgumentNullException.ThrowIfNull(paint);
        ArgumentNullException.ThrowIfNull(action);

        ShapePaint previousPaint = _paint;
        bool previousDeferPaintApplication =
            _deferPaintApplication;

        int vertexStart =
            _vertices.Count;

        int indexStart = _indices.Count;
        bool ownsSubmission = BeginSubmission();
        _paint = paint;
        _deferPaintApplication = true;

        try
        {
            action();

            ApplyPaint(
                paint,
                transform,
                vertexStart,
                _vertices.Count - vertexStart);
        }
        catch
        {
            _vertices.RemoveRange(vertexStart, _vertices.Count - vertexStart);
            _vertexPaints.RemoveRange(vertexStart, _vertexPaints.Count - vertexStart);
            _indices.RemoveRange(indexStart, _indices.Count - indexStart);
            CancelSubmission(ownsSubmission);
            throw;
        }
        finally
        {
            _paint = previousPaint;
            _deferPaintApplication =
                previousDeferPaintApplication;
            CompleteSubmission(ownsSubmission);
        }
    }

    /// <summary>Applies a paint using the complete local bounds of a shape.</summary>
    /// <param name="paint">Paint applied to the generated vertices.</param>
    /// <param name="transform">Transformation used to recover local coordinates.</param>
    /// <param name="vertexStart">Index of the first vertex.</param>
    /// <param name="vertexCount">Number of vertices to process.</param>
    private void ApplyPaint(
        ShapePaint paint,
        Matrix transform,
        int vertexStart,
        int vertexCount)
    {
        if (vertexCount <= 0)
            return;

        Matrix inverseTransform =
            Matrix.Invert(transform);

        bool useInverseTransform =
            IsFinite(inverseTransform);

        Vector2 boundsMin = new(
            float.MaxValue,
            float.MaxValue);

        Vector2 boundsMax = new(
            float.MinValue,
            float.MinValue);

        for (int i = vertexStart;
             i < vertexStart + vertexCount;
             i++)
        {
            Vector2 position = new(
                _vertices[i].Position.X,
                _vertices[i].Position.Y);

            Vector2 localPosition =
                useInverseTransform
                    ? Vector2.Transform(
                        position,
                        inverseTransform)
                    : position;

            boundsMin =
                Vector2.Min(boundsMin, localPosition);

            boundsMax =
                Vector2.Max(boundsMax, localPosition);
        }

        float width =
            boundsMax.X - boundsMin.X;

        float height =
            boundsMax.Y - boundsMin.Y;

        for (int i = vertexStart;
             i < vertexStart + vertexCount;
             i++)
        {
            ShapeVertex vertex =
                _vertices[i];

            Vector2 position = new(
                vertex.Position.X,
                vertex.Position.Y);

            Vector2 localPosition =
                useInverseTransform
                    ? Vector2.Transform(
                        position,
                        inverseTransform)
                    : position;

            Vector2 textureCoordinate = new(
                MathF.Abs(width) <= Epsilon
                    ? 0.5f
                    : (localPosition.X - boundsMin.X) / width,
                MathF.Abs(height) <= Epsilon
                    ? 0.5f
                    : (localPosition.Y - boundsMin.Y) / height);

            var context = new PaintVertexContext(
                position,
                localPosition,
                textureCoordinate,
                boundsMin,
                boundsMax);

            paint.Apply(
                ref vertex,
                in context);

            _vertices[i] = vertex;
        }
    }

    /// <summary>Checks that all matrix components are finite.</summary>
    /// <param name="matrix">Matrix to validate.</param>
    /// <returns>Whether every matrix component is finite.</returns>
    private static bool IsFinite(Matrix matrix) =>
        float.IsFinite(matrix.M11) &&
        float.IsFinite(matrix.M12) &&
        float.IsFinite(matrix.M13) &&
        float.IsFinite(matrix.M14) &&
        float.IsFinite(matrix.M21) &&
        float.IsFinite(matrix.M22) &&
        float.IsFinite(matrix.M23) &&
        float.IsFinite(matrix.M24) &&
        float.IsFinite(matrix.M31) &&
        float.IsFinite(matrix.M32) &&
        float.IsFinite(matrix.M33) &&
        float.IsFinite(matrix.M34) &&
        float.IsFinite(matrix.M41) &&
        float.IsFinite(matrix.M42) &&
        float.IsFinite(matrix.M43) &&
        float.IsFinite(matrix.M44);

    // =========================================================================
    // Vertex / Index
    // =========================================================================

    /// <summary>Appends a stroke vertex with zero texture coordinates.</summary>
    /// <param name="position">Transformed vertex position.</param>
    /// <returns>Index of the appended vertex.</returns>
    private int AddStrokeVertex(
        Vector2 position)
    {
        int index =
            _vertices.Count;

        AddVertex(
            position,
            Vector2.Zero);

        return index;
    }

    /// <summary>Appends a vertex and its associated paint.</summary>
    /// <param name="position">Transformed vertex position.</param>
    /// <param name="textureCoordinate">Initial texture coordinates.</param>
    private void AddVertex(
        Vector2 position,
        Vector2 textureCoordinate)
    {
        ShapeStrokeGeometry.ValidatePoint(position);
        ShapeStrokeGeometry.ValidatePoint(textureCoordinate);
        var vertex = new ShapeVertex(
            new Vector3(position, 0f),
            Color.White,
            textureCoordinate);

        if (!_deferPaintApplication)
        {
            var context = new PaintVertexContext(
                position,
                position,
                textureCoordinate,
                Vector2.Zero,
                Vector2.One);

            _paint.Apply(
                ref vertex,
                in context);
        }

        _vertices.Add(vertex);
        _vertexPaints.Add(_paint);
    }

    /// <summary>Appends two triangles referencing four consecutive vertices.</summary>
    /// <param name="start">Index of the first quad vertex.</param>
    private void AddQuadIndices(
        int start)
    {
        _indices.Add(start);
        _indices.Add(start + 1);
        _indices.Add(start + 3);

        _indices.Add(start + 1);
        _indices.Add(start + 2);
        _indices.Add(start + 3);
    }

    // =========================================================================
    // Flush
    // =========================================================================

    /// <summary>Starts tracking a complete shape for non-deferred rendering.</summary>
    /// <returns>Whether the caller owns the outermost shape submission.</returns>
    private bool BeginSubmission()
    {
        if (!_begun || _batchMode == DrawBatchMode.Deferred || _submissionActive)
            return false;

        _submissionActive = true;
        _submissionVertexStart = _vertices.Count;
        _submissionIndexStart = _indices.Count;
        _submissionDepth = _layerDepth;
        return true;
    }

    /// <summary>Rolls back incomplete geometry when the owning submission fails.</summary>
    /// <param name="ownsSubmission">Whether the caller owns the outermost shape submission.</param>
    private void CancelSubmission(bool ownsSubmission)
    {
        if (!ownsSubmission || !_submissionActive)
            return;

        _submissionActive = false;
        _vertices.RemoveRange(_submissionVertexStart, _vertices.Count - _submissionVertexStart);
        _vertexPaints.RemoveRange(_submissionVertexStart, _vertexPaints.Count - _submissionVertexStart);
        _indices.RemoveRange(_submissionIndexStart, _indices.Count - _submissionIndexStart);
    }

    /// <summary>Records or immediately draws a complete shape after paint application.</summary>
    /// <param name="ownsSubmission">Whether the caller owns the outermost shape submission.</param>
    private void CompleteSubmission(bool ownsSubmission)
    {
        if (!ownsSubmission || !_submissionActive)
            return;

        _submissionActive = false;
        int indexCount = _indices.Count - _submissionIndexStart;

        if (indexCount == 0)
            return;

        if (_batchMode == DrawBatchMode.Immediate)
        {
            try
            {
                Flush();
            }
            finally
            {
                _vertices.Clear();
                _vertexPaints.Clear();
                _indices.Clear();
                _paintCommands.Clear();
            }

            return;
        }

        float depth = _batchMode == DrawBatchMode.BackToFront ? -_submissionDepth : _submissionDepth;
        _shapeEntries.Add(new ShapeEntry(depth, _shapeEntries.Count, _submissionIndexStart, indexCount));
    }

    /// <summary>Copies triangle index ranges in the selected order without modifying shape vertices.</summary>
    /// <param name="indexCount">Total number of submitted triangle indices.</param>
    private void CopyIndicesForRendering(int indexCount)
    {
        if (_batchMode is not (DrawBatchMode.BackToFront or DrawBatchMode.FrontToBack))
        {
            _indices.CopyTo(0, _indexUpload, 0, indexCount);
            return;
        }

        _shapeEntries.Sort(static (left, right) =>
        {
            int order = left.Depth.CompareTo(right.Depth);
            return order != 0 ? order : left.Sequence.CompareTo(right.Sequence);
        });

        int offset = 0;

        foreach (ShapeEntry entry in _shapeEntries)
        {
            _indices.CopyTo(entry.StartIndex, _indexUpload, offset, entry.IndexCount);
            offset += entry.IndexCount;
        }

        if (offset != indexCount)
            throw new InvalidOperationException("The shape sorting ranges do not cover the submitted geometry.");
    }

    /// <summary>Uploads the accumulated shape geometry and renders consecutive compatible paint commands.</summary>
    private void Flush()
    {
        int vertexCount =
            _vertices.Count;

        int indexCount =
            _indices.Count;

        if (vertexCount == 0 ||
            indexCount == 0)
        {
            return;
        }

        if (_shader is null ||
            _camera is null)
        {
            throw new InvalidOperationException(
                "ShapeBatch is not initialized.");
        }

        EnsureUploadArrays(
            vertexCount,
            indexCount);

        _vertices.CopyTo(
            0,
            _vertexUpload,
            0,
            vertexCount);

        CopyIndicesForRendering(indexCount);

        EnsureBuffers(
            vertexCount,
            indexCount);

        _vertexBuffer!.SetData(
            _vertexUpload,
            0,
            vertexCount);

        _indexBuffer!.SetData(
            _indexUpload,
            0,
            indexCount);

        _graphicsDevice.SetVertexBuffer(
            _vertexBuffer);

        _graphicsDevice.Indices =
            _indexBuffer;

        if (_shader is IShaderTransform transform)
        {
            transform.Camera =
                _camera;

            transform.Transform =
                Matrix.Identity;
        }

        BuildPaintCommands();

        for (int i = 0; i < _paintCommands.Count; i++)
        {
            PaintCommand command =
                _paintCommands[i];

            command.Paint.ConfigureShader(_shader);
            _shader.Apply();

            foreach (EffectPass pass in
                     _shader.CurrentTechnique.Passes)
            {
                pass.Apply();

                _graphicsDevice.Textures[0] =
                    _whiteTexture;

                _graphicsDevice.SamplerStates[0] =
                    SamplerState.LinearClamp;

                command.Paint.ApplyDeviceState(
                    _graphicsDevice);

                _graphicsDevice.DrawIndexedPrimitives(
                    PrimitiveType.TriangleList,
                    0,
                    command.StartIndex,
                    command.IndexCount / 3);
            }
        }
    }

    /// <summary>Builds paint commands using the same index order uploaded to the GPU.</summary>
    private void BuildPaintCommands()
    {
        _paintCommands.Clear();

        for (int startIndex = 0;
             startIndex < _indices.Count;
             startIndex += 3)
        {
            ShapePaint paint =
                _vertexPaints[_indexUpload[startIndex]];

            int commandIndex =
                _paintCommands.Count - 1;

            if (commandIndex >= 0 &&
                _paintCommands[commandIndex].Paint
                    .CanBatchWith(paint))
            {
                PaintCommand command =
                    _paintCommands[commandIndex];

                _paintCommands[commandIndex] =
                    new PaintCommand(
                        command.ShapePaint,
                        command.StartIndex,
                        command.IndexCount + 3);

                continue;
            }

            _paintCommands.Add(
                new PaintCommand(
                    paint,
                    startIndex,
                    3));
        }
    }

    // =========================================================================
    // Upload Arrays
    // =========================================================================

    /// <summary>Grows reusable CPU upload arrays when necessary.</summary>
    /// <param name="vertexCount">Required vertex capacity.</param>
    /// <param name="indexCount">Required index capacity.</param>
    private void EnsureUploadArrays(
        int vertexCount,
        int indexCount)
    {
        if (_vertexUpload.Length < vertexCount)
        {
            _vertexUpload =
                new ShapeVertex[
                    GrowCapacity(
                        _vertexUpload.Length,
                        vertexCount)];
        }

        if (_indexUpload.Length < indexCount)
        {
            _indexUpload =
                new int[
                    GrowCapacity(
                        _indexUpload.Length,
                        indexCount)];
        }
    }

    /// <summary>Calculates a grown capacity that accommodates the requested amount.</summary>
    /// <param name="current">Current capacity.</param>
    /// <param name="required">Minimum required capacity.</param>
    /// <returns>Capacity large enough for the requested amount.</returns>
    private static int GrowCapacity(
        int current,
        int required)
    {
        int capacity =
            current <= 0
                ? 256
                : current;

        while (capacity < required)
        {
            int next =
                capacity * 2;

            if (next <= capacity)
                return required;

            capacity = next;
        }

        return capacity;
    }

    // =========================================================================
    // Buffers
    // =========================================================================

    /// <summary>Creates or grows the required GPU buffers.</summary>
    /// <param name="vertexCount">Required GPU vertex capacity.</param>
    /// <param name="indexCount">Required GPU index capacity.</param>
    private void EnsureBuffers(
        int vertexCount,
        int indexCount)
    {
        if (_vertexBuffer is null ||
            _vertexBuffer.VertexCount < vertexCount)
        {
            _vertexBuffer?.Dispose();

            _vertexBuffer =
                new DynamicVertexBuffer(
                    _graphicsDevice,
                    ShapeVertex.VertexDeclaration,
                    GrowCapacity(
                        _vertexBuffer?.VertexCount ??
                        InitialVertexCapacity,
                        vertexCount),
                    BufferUsage.WriteOnly);
        }

        if (_indexBuffer is null ||
            _indexBuffer.IndexCount < indexCount)
        {
            _indexBuffer?.Dispose();

            _indexBuffer =
                new IndexBuffer(
                    _graphicsDevice,
                    IndexElementSize.ThirtyTwoBits,
                    GrowCapacity(
                        _indexBuffer?.IndexCount ??
                        InitialIndexCapacity,
                        indexCount),
                    BufferUsage.WriteOnly);
        }
    }

    // =========================================================================
    // State
    // =========================================================================

    /// <summary>Rejects geometry submission outside an active batch.</summary>
    private void CheckBegin()
    {
        CheckDisposed();

        if (!_begun)
        {
            throw new InvalidOperationException(
                "ShapeBatch.Begin must be called first.");
        }
    }

    /// <summary>Rejects operations after graphics resources have been released.</summary>
    private void CheckDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(
                nameof(ShapeBatch));
        }
    }

    // =========================================================================
    // Dispose
    // =========================================================================

    /// <summary>
    /// Releases graphics resources used by this batch.
    /// </summary>
    /// <remarks>
    /// Calling this method more than once is safe.
    /// </remarks>
    public void Dispose()
    {
        if (_disposed)
            return;

        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
        _whiteTexture.Dispose();

        _vertexBuffer = null;
        _indexBuffer = null;

        _vertices.Clear();
        _vertexPaints.Clear();
        _indices.Clear();
        _paintCommands.Clear();
        _shapeEntries.Clear();
        _submissionActive = false;

        _shader = null;
        _camera = null;

        _disposed = true;
    }

    /// <summary>Identifies a complete shape's triangle range and stable depth sort key.</summary>
    private readonly struct ShapeEntry
    {
        /// <summary>Depth key in ascending sort order.</summary>
        public readonly float Depth;

        /// <summary>Number of triangle indices belonging to the shape.</summary>
        public readonly int IndexCount;

        /// <summary>Original submission index for equal-depth ordering.</summary>
        public readonly int Sequence;

        /// <summary>Start of the shape in the original index collection.</summary>
        public readonly int StartIndex;

        /// <summary>Creates a shape sorting entry.</summary>
        /// <param name="depth">Depth key in ascending sort order.</param>
        /// <param name="sequence">Original shape submission index.</param>
        /// <param name="startIndex">Start of the shape's triangle indices.</param>
        /// <param name="indexCount">Number of indices in the shape.</param>
        public ShapeEntry(float depth, int sequence, int startIndex, int indexCount)
        {
            Depth = depth;
            Sequence = sequence;
            StartIndex = startIndex;
            IndexCount = indexCount;
        }
    }
}

using Microsoft.Xna.Framework;
using Sachssoft.Engine.Collections;
using Sachssoft.Engine.Geometry;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Represents a vector shape containing a collection of vector paths.
/// </summary>
public class VectorShape : EngineObject<VectorShapeDefinition>
{
    /// <summary>The default approximate sampling distance of vector curves.</summary>
    private const float DefaultSampleLength = 4f;

    /// <summary>The runtime paths bound to the shape definition.</summary>
    private readonly DefinitionBindingCollection<VectorPathDefinition, VectorPath> _paths;

    /// <summary>The editable connection to the bound path collection.</summary>
    private readonly IList<VectorPath> _mutablePaths;

    /// <summary>The optional source of world-space transformations.</summary>
    private readonly ITransform2? _source;

    /// <summary>The last transform state synchronized with the source.</summary>
    private readonly Transform2State? _transformState;

    /// <summary>The registry for creating the shape's vector segments.</summary>
    private readonly VectorSegmentRegistry _segmentRegistry;

    /// <summary>
    /// Occurs while the vector geometry is being changed interactively.
    /// </summary>
    public event EventHandler? Changing;

    /// <summary>
    /// Occurs when a vector geometry change is completed.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Initializes a new instance of the <see cref="VectorShape"/> class
    /// using a new definition and the default vector segment registry.
    /// </summary>
    public VectorShape()
        : this(new VectorShapeDefinition())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="VectorShape"/> class.
    /// </summary>
    /// <param name="definition">
    /// The definition describing the vector shape.
    /// </param>
    /// <param name="segmentRegistry">
    /// The vector segment registry used by the shape and its child objects.
    /// When <see langword="null"/>, the default vector segment registry is used.
    /// </param>
    public VectorShape(
        VectorShapeDefinition definition,
        VectorSegmentRegistry? segmentRegistry = null)
        : base(definition)
    {
        _segmentRegistry =
            segmentRegistry ?? VectorSegmentRegistry.Default;

        //_paths = new DefinitionBindingCollection<VectorPathDefinition, VectorPath>(
        //    definition.Paths,
        //    DefinitionBindingFactoryBuilder<VectorPathDefinition, VectorPath>
        //        .Create()
        //        .WithCreateInstance(d => new VectorPath(d)
        //        {
        //            Owner = this
        //        })
        //        .WithReleaseInstance((d, o) => o.Owner = null)
        //        .Build());

        _paths = DefinitionBindingConnection.Create(
            this,
            definition.Paths,
            DefinitionBindingFactoryBuilder<VectorPathDefinition, VectorPath>
                .Create()
                .WithCreateInstance(d => new VectorPath(d, this))
                .WithAttachInstance((d, o) => o.Owner = this)
                .WithReleaseInstance((d, o) => o.Owner = null)
                .Build());

        _mutablePaths = DefinitionBindingConnection.Connect(
            this,
            _paths);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="VectorShape"/> class
    /// using the specified transform source.
    /// </summary>
    /// <param name="source">
    /// The transform source used by the shape.
    /// </param>
    /// <param name="segmentRegistry">
    /// The vector segment registry used by the shape and its child objects.
    /// When <see langword="null"/>, the default vector segment registry is used.
    /// </param>
    public VectorShape(
        ITransform2? source,
        VectorSegmentRegistry? segmentRegistry = null)
        : this(new VectorShapeDefinition(), segmentRegistry)
    {
        _source = source;

        if (source != null)
            _transformState = new Transform2State(source);
    }

    /// <summary>
    /// Gets the vector paths that define the shape.
    /// </summary>
    public IReadOnlyList<VectorPath> Paths => _paths;

    /// <summary>Gets the editable path collection.</summary>
    internal IList<VectorPath> MutablePaths => _mutablePaths;

    /// <summary>
    /// Gets the vector segment registry used by this shape and its
    /// child vector objects.
    /// </summary>
    public VectorSegmentRegistry SegmentRegistry => _segmentRegistry;

    /// <summary>
    /// Gets whether the shape is locked and cannot be modified.
    /// </summary>
    public bool IsLocked => Definition.IsLocked;

    /// <summary>
    /// Gets the transform source associated with the shape.
    /// </summary>
    public ITransform2? TransformSource => _source;

    /// <summary>
    /// Gets a value indicating whether the vector geometry has changed.
    /// </summary>
    public bool IsChanged { get; private set; }

    /// <inheritdoc/>
    protected override void OnLoad()
    {
        base.OnLoad();
        Definition.Paths.CollectionChanged += PathsCollectionChanged;
    }

    /// <inheritdoc/>
    protected override Task OnLoadAsync(CancellationToken cancellationToken = default)
    {
        Definition.Paths.CollectionChanged += PathsCollectionChanged;
        return base.OnLoadAsync();
    }

    /// <inheritdoc/>
    protected override void OnUnload()
    {
        Definition.Paths.CollectionChanged -= PathsCollectionChanged;
        base.OnUnload();
    }

    /// <summary>Receives changes to the collection of path definitions.</summary>
    /// <param name="sender">The collection raising the notification.</param>
    /// <param name="e">The collection change details.</param>
    private void PathsCollectionChanged(
        object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
    }

    /// <summary>
    /// Gets the sampled point vertices of all vector paths.
    /// </summary>
    /// <param name="valueMode">
    /// Specifies whether the returned vertices use absolute or relative coordinates.
    /// </param>
    /// <param name="trim">
    /// Specifies whether relative vertices are trimmed to the bounds of the shape.
    /// </param>
    /// <param name="sampleLength">
    /// The desired approximate distance between consecutive sampled vertices.
    /// </param>
    /// <returns>
    /// A collection containing the sampled point vertices of each vector path.
    /// </returns>
    public IReadOnlyList<IReadOnlyList<Point2>> GetPointVertices(
        ValueMode valueMode = ValueMode.Absolute,
        bool trim = true,
        float sampleLength = DefaultSampleLength)
    {
        if (sampleLength <= 0f)
            throw new ArgumentOutOfRangeException(nameof(sampleLength));

        var polygons = new IReadOnlyList<Point2>[Paths.Count];

        for (int i = 0; i < Paths.Count; i++)
            polygons[i] = Paths[i].GetVertices(sampleLength);

        if (valueMode == ValueMode.Absolute)
            return polygons;

        if (!TryGetBounds(out Bounds2 bounds, sampleLength))
            return polygons;

        float width = bounds.Size.Width;
        float height = bounds.Size.Height;

        for (int i = 0; i < polygons.Length; i++)
        {
            IReadOnlyList<Point2> points = polygons[i];
            var relative = new Point2[points.Count];

            for (int j = 0; j < points.Count; j++)
            {
                Point2 point = points[j];

                relative[j] = new Point2(
                    width != 0f
                        ? (point.X - (trim ? bounds.X : 0f)) / width
                        : 0f,
                    height != 0f
                        ? (point.Y - (trim ? bounds.Y : 0f)) / height
                        : 0f);
            }

            polygons[i] = relative;
        }

        return polygons;
    }

    /// <summary>
    /// Gets the sampled vector vertices of all vector paths.
    /// </summary>
    /// <param name="valueMode">
    /// Specifies whether the returned vertices use absolute or relative coordinates.
    /// </param>
    /// <param name="trim">
    /// Specifies whether relative vertices are trimmed to the bounds of the shape.
    /// </param>
    /// <param name="sampleLength">
    /// The desired approximate distance between consecutive sampled vertices.
    /// </param>
    /// <returns>
    /// A collection containing the sampled vector vertices of each vector path.
    /// </returns>
    public IReadOnlyList<IReadOnlyList<Vector2>> GetVectorVertices(
        ValueMode valueMode = ValueMode.Absolute,
        bool trim = true,
        float sampleLength = DefaultSampleLength)
    {
        IReadOnlyList<IReadOnlyList<Point2>> pointPolygons =
            GetPointVertices(valueMode, trim, sampleLength);

        var polygons =
            new IReadOnlyList<Vector2>[pointPolygons.Count];

        for (int i = 0; i < pointPolygons.Count; i++)
        {
            IReadOnlyList<Point2> points = pointPolygons[i];
            var vectors = new Vector2[points.Count];

            for (int j = 0; j < points.Count; j++)
                vectors[j] = new Vector2(points[j].X, points[j].Y);

            polygons[i] = vectors;
        }

        return polygons;
    }

    /// <summary>
    /// Creates a polygon path from the sampled vector geometry.
    /// </summary>
    /// <param name="valueMode">
    /// Specifies whether the generated path uses absolute or relative coordinates.
    /// </param>
    /// <param name="trim">
    /// Specifies whether relative vertices are trimmed to the bounds of the shape.
    /// </param>
    /// <param name="sampleLength">
    /// The desired approximate distance between consecutive sampled vertices.
    /// </param>
    /// <returns>
    /// A new path containing the sampled polygon contours.
    /// </returns>
    public Path ToPath(
        ValueMode valueMode = ValueMode.Absolute,
        bool trim = true,
        float sampleLength = DefaultSampleLength)
    {
        IReadOnlyList<IReadOnlyList<Point2>> polygons =
            GetPointVertices(valueMode, trim, sampleLength);

        var result = new Point2[polygons.Count][];

        for (int i = 0; i < polygons.Count; i++)
        {
            IReadOnlyList<Point2> polygon = polygons[i];
            var points = new Point2[polygon.Count];

            for (int j = 0; j < polygon.Count; j++)
                points[j] = polygon[j];

            result[i] = points;
        }

        return result.Length == 0
            ? Path.Empty
            : new Path(result);
    }

    /// <summary>
    /// Attempts to calculate the bounds of all sampled vector paths.
    /// </summary>
    /// <param name="bounds">
    /// Receives the bounds of the complete vector shape when successful.
    /// </param>
    /// <param name="sampleLength">
    /// The desired approximate distance between consecutive sampled vertices.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the shape contains at least one vertex;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool TryGetBounds(
        out Bounds2 bounds,
        float sampleLength = DefaultSampleLength)
    {
        if (sampleLength <= 0f)
            throw new ArgumentOutOfRangeException(nameof(sampleLength));

        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        bool hasVertex = false;

        for (int i = 0; i < Paths.Count; i++)
        {
            Point2[] vertices = Paths[i].GetVertices(sampleLength);

            for (int j = 0; j < vertices.Length; j++)
            {
                Point2 vertex = vertices[j];

                minX = MathF.Min(minX, vertex.X);
                minY = MathF.Min(minY, vertex.Y);
                maxX = MathF.Max(maxX, vertex.X);
                maxY = MathF.Max(maxY, vertex.Y);
                hasVertex = true;
            }
        }

        if (!hasVertex)
        {
            bounds = default;
            return false;
        }

        bounds = new Bounds2(
            new Point2(minX, minY),
            new Size2(maxX - minX, maxY - minY));

        return true;
    }

    /// <summary>
    /// Applies changes from the transform source to the vector geometry.
    /// </summary>
    public void ApplyTransform()
    {
        if (_source == null ||
            _transformState == null ||
            !_transformState.IsChanged)
        {
            return;
        }

        Matrix oldTransform = CreateTransformMatrix(
            _transformState.Position,
            _transformState.Size,
            _transformState.Scale,
            _transformState.Rotation,
            _transformState.RotationPivot,
            _transformState.Skew);

        Matrix newTransform = CreateTransformMatrix(
            GetPosition(_source),
            GetSize(_source),
            GetScale(_source),
            GetRotation(_source),
            GetRotationPivot(_source),
            GetSkew(_source));

        if (!IsFiniteAffineTransform(newTransform))
            return;

        float determinant = oldTransform.Determinant();

        if (float.IsFinite(determinant) && MathF.Abs(determinant) > 1e-6f)
        {
            Matrix deltaTransform = Matrix.Invert(oldTransform) * newTransform;

            if (!TryApplyTransform(deltaTransform))
                return;
        }

        _transformState.UpdateState();
        NotifyChanged();
    }

    /// <summary>
    /// Resets the changed state of the vector shape.
    /// </summary>
    public void UpdateState()
    {
        IsChanged = false;
    }

    /// <summary>Notifies listeners that interactive vector editing has begun.</summary>
    internal void NotifyChanging()
    {
        Changing?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Marks vector geometry as changed and notifies listeners once until reset.</summary>
    internal void NotifyChanged()
    {
        if (IsChanged)
            return;

        IsChanged = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Applies a world-space affine transformation to each distinct node definition and arc basis.
    /// </summary>
    /// <param name="transform">The transformation to bake into the vector geometry.</param>
    /// <returns>Whether the geometry could be transformed without introducing invalid coordinates or curve bases.</returns>
    internal bool TryApplyTransform(Matrix transform)
    {
        if (transform == Matrix.Identity)
            return true;

        if (!IsFiniteAffineTransform(transform))
            return false;

        var nodes = new HashSet<VectorNode>(ReferenceEqualityComparer.Instance);
        var positions = new Dictionary<VectorNodeDefinition, Point2>(ReferenceEqualityComparer.Instance);
        var arcTransforms = new Dictionary<VectorArcSegmentDefinitionBase, Matrix>(ReferenceEqualityComparer.Instance);
        var linear = Matrix.Identity;
        linear.M11 = transform.M11;
        linear.M12 = transform.M12;
        linear.M21 = transform.M21;
        linear.M22 = transform.M22;

        foreach (var path in Paths)
        {
            nodes.Add(path.Start);

            foreach (var segment in path.Segments)
            {
                nodes.Add(segment.Node);

                foreach (var controlNode in segment.GetControlNodes())
                    nodes.Add(controlNode);

                if (linear != Matrix.Identity && segment.Definition is VectorArcSegmentDefinitionBase arc &&
                    !arcTransforms.ContainsKey(arc))
                {
                    Matrix basis = VectorArcGeometry.GetCurveTransform(arc) * linear;

                    if (!VectorArcGeometry.IsValidCurveTransform(basis))
                        return false;

                    arcTransforms.Add(arc, basis);
                }
            }
        }

        // Validate every position before changing any definitions. Multiple runtime
        // nodes may refer to a single definition, which must be transformed only once.
        foreach (var node in nodes)
        {
            if (positions.ContainsKey(node.Definition))
                continue;

            Vector2 position = Vector2.Transform(node.Position.ToVector2(), transform);

            if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
                return false;

            positions.Add(node.Definition, new Point2(position));
        }

        foreach (var entry in positions)
            entry.Key.Position = entry.Value;

        foreach (var entry in arcTransforms)
            VectorArcGeometry.SetCurveTransform(entry.Key, entry.Value);

        foreach (var node in nodes)
            node.Reload();

        return true;
    }

    /// <summary>
    /// Aligns the source transform snapshot after a selection binding has synchronized the same target.
    /// </summary>
    /// <param name="target">The target whose transform has already been baked or refitted.</param>
    internal void SynchronizeTransformSource(ISelectionTarget2Definition target)
    {
        if (ReferenceEquals(_source, target) ||
            (_source is IEngineObject engineObject && ReferenceEquals(engineObject.Definition, target)))
        {
            _transformState?.UpdateState();
        }
    }

    /// <summary>
    /// Determines whether the components used for a two-dimensional affine transform are finite.
    /// </summary>
    /// <param name="transform">The matrix to validate.</param>
    /// <returns>Whether its two-dimensional linear and translation components are finite.</returns>
    internal static bool IsFiniteAffineTransform(Matrix transform)
    {
        return float.IsFinite(transform.M11) && float.IsFinite(transform.M12) &&
            float.IsFinite(transform.M21) && float.IsFinite(transform.M22) &&
            float.IsFinite(transform.M41) && float.IsFinite(transform.M42);
    }

    /// <summary>Creates the world transformation from the source's supported transform capabilities.</summary>
    /// <param name="position">The translation.</param>
    /// <param name="size">The unscaled dimensions.</param>
    /// <param name="scale">The scale factors.</param>
    /// <param name="rotation">The rotation in radians.</param>
    /// <param name="rotationPivot">The normalized rotation pivot.</param>
    /// <param name="skew">The horizontal and vertical shear factors.</param>
    /// <returns>The composed transform.</returns>
    private Matrix CreateTransformMatrix(
        Point2 position,
        Size2 size,
        Vector2 scale,
        float rotation,
        Point2 rotationPivot,
        Vector2 skew)
    {
        var matrix = Matrix.Identity;
        var actualSize = Vector2.One;

        if (_source is IReadOnlyTransformSize2)
        {
            matrix *= Matrix.CreateScale(
                size.Width,
                size.Height,
                1f);

            actualSize = size.ToVector2();
        }

        if (_source is IReadOnlyTransformScale2)
        {
            matrix *= Matrix.CreateScale(
                scale.X,
                scale.Y,
                1f);

            actualSize *= scale;
        }

        if (_source is IReadOnlyTransformSkew2 && skew != Vector2.Zero)
            matrix *= MatrixUtils.CreateSkew(skew.X, skew.Y);

        if (_source is IReadOnlyTransformRotation2)
        {
            Vector2 pivot =
                _source is IReadOnlyTransformRotationPivot2
                    ? actualSize * rotationPivot.ToVector2()
                    : Vector2.Zero;

            matrix *= Matrix.CreateTranslation(
                -pivot.X,
                -pivot.Y,
                0f);

            matrix *= Matrix.CreateRotationZ(rotation);

            matrix *= Matrix.CreateTranslation(
                pivot.X,
                pivot.Y,
                0f);
        }

        if (_source is IReadOnlyTransformPosition2)
        {
            matrix *= Matrix.CreateTranslation(
                position.X,
                position.Y,
                0f);
        }

        return matrix;
    }

    /// <summary>Gets the position supported by the source.</summary>
    /// <param name="source">The transform source.</param>
    /// <returns>The source position or zero.</returns>
    private static Point2 GetPosition(ITransform2 source)
    {
        return source is IReadOnlyTransformPosition2 position
            ? position.Position
            : Point2.Zero;
    }

    /// <summary>Gets the size supported by the source.</summary>
    /// <param name="source">The transform source.</param>
    /// <returns>The source dimensions or unit size.</returns>
    private static Size2 GetSize(ITransform2 source)
    {
        return source is IReadOnlyTransformSize2 size
            ? size.Size
            : new Size2(1f);
    }

    /// <summary>Gets the scale supported by the source.</summary>
    /// <param name="source">The transform source.</param>
    /// <returns>The scale factors or unit scale.</returns>
    private static Vector2 GetScale(ITransform2 source)
    {
        return source is IReadOnlyTransformScale2 scale
            ? scale.Scale
            : Vector2.One;
    }

    /// <summary>Gets the rotation supported by the source.</summary>
    /// <param name="source">The transform source.</param>
    /// <returns>The rotation in radians or zero.</returns>
    private static float GetRotation(ITransform2 source)
    {
        return source is IReadOnlyTransformRotation2 rotation
            ? rotation.Rotation
            : 0f;
    }

    /// <summary>Gets the normalized rotation pivot supported by the source.</summary>
    /// <param name="source">The transform source.</param>
    /// <returns>The pivot or zero.</returns>
    private static Point2 GetRotationPivot(ITransform2 source)
    {
        return source is IReadOnlyTransformRotationPivot2 pivot
            ? pivot.RotationPivot
            : Point2.Zero;
    }

    /// <summary>Gets the shear factors supported by the source.</summary>
    /// <param name="source">The transform source.</param>
    /// <returns>The shear factors or zero.</returns>
    private static Vector2 GetSkew(ITransform2 source)
    {
        return source is IReadOnlyTransformSkew2 skew
            ? skew.Skew
            : Vector2.Zero;
    }
}
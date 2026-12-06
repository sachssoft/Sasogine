using Microsoft.Xna.Framework;
using System;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Connects a <see cref="VectorShape"/> with a two-dimensional
/// selection target.
/// </summary>
/// <remarks>
/// The binding synchronizes selection transformations with the vector
/// geometry and refits the selection bounds after vector editing.
/// </remarks>
public sealed class VectorShapeSelectionBinding
{
    /// <summary>The selected definition supplying the world position.</summary>
    private readonly ISelectionMovable2Definition _movable;

    /// <summary>The selection definition supplying the current transform.</summary>
    private readonly ISelectionTarget2Definition _target;

    /// <summary>The vector geometry being synchronized.</summary>
    private readonly VectorShape _shape;

    /// <summary>The transform already baked into the world-space nodes.</summary>
    private Matrix _lastTransform = Matrix.Identity;

    /// <summary>Whether the initial geometry and transform have been synchronized.</summary>
    private bool _isInitialized;

    /// <summary>
    /// Occurs while the vector geometry is being edited.
    /// </summary>
    public event EventHandler? Changing;

    /// <summary>
    /// Occurs after the vector geometry or its selection transformation
    /// has been completed.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="VectorShapeSelectionBinding"/> class.
    /// </summary>
    /// <param name="shape">
    /// The vector shape whose geometry is synchronized.
    /// </param>
    /// <param name="target">
    /// The selection target definition associated with the shape.
    /// </param>
    public VectorShapeSelectionBinding(
        VectorShape shape,
        ISelectionTarget2Definition target)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(target);

        if (target is not ISelectionMovable2Definition movable)
        {
            throw new ArgumentException(
                "The selection target must support two-dimensional movement.",
                nameof(target));
        }

        if (target is not ISelectionResizable2Definition)
        {
            throw new ArgumentException(
                "The selection target must support two-dimensional resizing.",
                nameof(target));
        }

        _shape = shape;
        _target = target;
        _movable = movable;

        _shape.Changing += ShapeChanging;
        _shape.Changed += ShapeChanged;
    }

    /// <summary>
    /// Gets the associated vector shape.
    /// </summary>
    public VectorShape Shape => _shape;

    /// <summary>
    /// Gets the associated selection target definition.
    /// </summary>
    public ISelectionTarget2Definition Target => _target;

    /// <summary>
    /// Initializes the vector geometry and establishes the initial
    /// transformation state.
    /// </summary>
    public void Initialize()
    {
        if (_isInitialized)
            return;

        Trim();
        FitSelectionBounds();

        _isInitialized = true;

        Changed?.Invoke(
            this,
            EventArgs.Empty);
    }

    /// <summary>
    /// Gets the transformation that must be applied while a selection
    /// transformation is in progress.
    /// </summary>
    /// <returns>
    /// The transformation relative to the last transformation that was
    /// baked into the vector nodes.
    /// </returns>
    public Matrix GetLiveTransform()
    {
        Matrix transform =
            SelectionToolExtensions.ToMatrix(_target);

        if (transform == _lastTransform)
            return Matrix.Identity;

        float determinant = _lastTransform.Determinant();

        if (!float.IsFinite(determinant) || MathF.Abs(determinant) <= 1e-6f)
            return Matrix.Identity;

        Matrix delta = Matrix.Invert(_lastTransform) * transform;
        return VectorShape.IsFiniteAffineTransform(delta) ? delta : Matrix.Identity;
    }

    /// <summary>
    /// Notifies the binding that a selection transformation has started.
    /// </summary>
    public void OnTransformStarted()
    {
    }

    /// <summary>
    /// Notifies the binding that a selection transformation is changing.
    /// </summary>
    public void OnTransformChanged()
    {
    }

    /// <summary>
    /// Notifies the binding that a selection transformation has completed.
    /// </summary>
    public void OnTransformCompleted()
    {
        TransformNodes();
        _shape.UpdateState();

        Changed?.Invoke(
            this,
            EventArgs.Empty);
    }

    /// <summary>
    /// Refits the selection position and size to the current vector
    /// geometry while preserving rotation, scale, skew, and rotation pivot.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the bounds were successfully fitted;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool FitSelectionBounds()
    {
        var polygons = _shape.GetVectorVertices(
            ValueMode.Absolute,
            trim: false);

        if (!_target.FitBoundsPreserveRotation(polygons))
            return false;

        _lastTransform = SelectionToolExtensions.ToMatrix(_target);
        _shape.SynchronizeTransformSource(_target);
        _shape.UpdateState();

        return true;
    }

    /// <summary>Forwards the start of interactive vector editing to binding listeners.</summary>
    /// <param name="sender">The shape raising the notification.</param>
    /// <param name="e">The event details.</param>
    private void ShapeChanging(
        object? sender,
        EventArgs e)
    {
        Changing?.Invoke(
            this,
            EventArgs.Empty);
    }

    /// <summary>Refits the selection after vector edits and notifies binding listeners.</summary>
    /// <param name="sender">The shape raising the notification.</param>
    /// <param name="e">The event details.</param>
    private void ShapeChanged(
        object? sender,
        EventArgs e)
    {
        FitSelectionBounds();

        Changed?.Invoke(
            this,
            EventArgs.Empty);
    }

    /// <summary>
    /// Places the initial vector geometry in world space while preserving all curve bases.
    /// </summary>
    private void Trim()
    {
        if (!_shape.TryGetBounds(out Bounds2 bounds))
            return;

        Vector2 position = _movable.Position.ToVector2();
        Vector2 offset = new Vector2(bounds.X, bounds.Y);

        if (!_shape.TryApplyTransform(Matrix.CreateTranslation(position.X, position.Y, 0f)))
            return;

        _movable.Position = new Point2(position + offset);
    }

    /// <summary>
    /// Bakes the selection's final transform into the world-space geometry once.
    /// </summary>
    private void TransformNodes()
    {
        Matrix transform = SelectionToolExtensions.ToMatrix(_target);

        if (transform == _lastTransform)
            return;

        if (!VectorShape.IsFiniteAffineTransform(transform))
            return;

        float determinant = _lastTransform.Determinant();

        if (!float.IsFinite(determinant))
            return;

        if (MathF.Abs(determinant) <= 1e-6f)
        {
            _lastTransform = transform;
            _shape.SynchronizeTransformSource(_target);
            return;
        }

        Matrix delta = Matrix.Invert(_lastTransform) * transform;

        if (!_shape.TryApplyTransform(delta))
            return;

        _lastTransform = transform;
        _shape.SynchronizeTransformSource(_target);
    }
}

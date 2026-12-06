using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides a selection layer that allows selected targets to be moved,
/// resized, rotated, and optionally skewed.
/// </summary>
public sealed class SelectionToolTransformLayer : SelectionToolLayer
{
    /// <summary>The helper for moving selected targets.</summary>
    private readonly SelectionToolMoveHelper _move;

    /// <summary>The helper for resizing selected targets.</summary>
    private readonly SelectionToolResizeHelper _resize;

    /// <summary>The helper for rotating selected targets and editing their pivots.</summary>
    private readonly SelectionToolRotationHelper _rotation;

    /// <summary>The helper for skewing supported selection targets.</summary>
    private readonly SelectionToolSkewHelper _skew;

    /// <summary>Whether the drag-start transform is valid for inverse coordinate conversion.</summary>
    private bool _hasDragTransform;

    /// <summary>The rotation captured at the start of the drag.</summary>
    private float _dragStartRotation;

    /// <summary>The normalized pivot captured at the start of the drag.</summary>
    private Point2 _dragStartPivot;

    /// <summary>The position captured at the start of the drag.</summary>
    private Point2 _dragStartPosition;

    /// <summary>The unscaled size captured at the start of the drag.</summary>
    private Size2 _dragStartSize;

    /// <summary>The effective scale captured at the start of the drag.</summary>
    private Vector2 _dragStartScale;

    /// <summary>The shear factors captured at the start of the drag.</summary>
    private Vector2 _dragStartSkew;

    /// <summary>
    /// Initializes a new instance of the <see cref="SelectionToolTransformLayer"/> class.
    /// </summary>
    public SelectionToolTransformLayer()
    {
        _move = new SelectionToolMoveHelper();
        _resize = new SelectionToolResizeHelper();
        _rotation = new SelectionToolRotationHelper();
        _skew = new SelectionToolSkewHelper();

        Nodes.Add(_move.Node);

        foreach (var node in _resize.Nodes)
            Nodes.Add(node);

        foreach (var node in _rotation.Nodes)
            Nodes.Add(node);

        foreach (var node in _skew.Nodes)
            Nodes.Add(node);
    }

    /// <inheritdoc/>
    protected internal override void OnTargetInvalidated(
        SelectionToolLayerContext context,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        _move.OnTargetInvalidated(
            context,
            target,
            definition);

        _resize.OnTargetInvalidated(
            context,
            target,
            definition);

        _rotation.OnTargetInvalidated(context, target, definition);
        _skew.OnTargetInvalidated(context, target, definition);

        GetRotation(target, definition, out var size, out var rotation, out var pivot);
        Vector2 skew = GetSkew(target, definition);
        Vector2 scale = GetScale(target, definition, skew);

        if (!IsInvertible(scale, skew) || !float.IsFinite(rotation))
            return;

        if (skew != Vector2.Zero)
        {
            // The actual rotation pivot is not sheared by the rendering transform.
            Vector2 pivotPosition = GetScaledPivot(size, pivot, scale);
            Vector2 localPivot = RemoveSkew(pivotPosition, skew) / scale;
            var pivotNode = _rotation.PivotNode;
            pivotNode.Position = new Point2(localPivot.X - pivotNode.Size.Width / 2f,
                localPivot.Y - pivotNode.Size.Height / 2f);
        }

        // Keep the handle's gap independent of shear and scale, so dragging the
        // handle translates its corresponding edge by the same world-space amount.
        foreach (var node in _skew.Nodes)
        {
            node.Rotation = rotation;
            Vector2 halfSize = node.Size.ToVector2() / 2f;
            Vector2 center = node.Position.ToVector2() + halfSize;
            Vector2 edge = new Vector2(Math.Clamp(center.X, 0f, MathF.Max(0f, size.Width)),
                Math.Clamp(center.Y, 0f, MathF.Max(0f, size.Height)));
            Vector2 localOffset = RemoveSkew(center - edge, skew) / scale;
            node.Position = new Point2(edge + localOffset - halfSize);
        }
    }

    /// <inheritdoc/>
    protected internal override bool AllowHandle(
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        Vector2 skew = GetSkew(target, definition);

        if (!IsInvertible(GetScale(target, definition, skew), skew))
            return false;

        return _move.AllowHandle(
                   node,
                   target,
                   definition) ||
               _resize.AllowHandle(
                   node,
                   target,
                   definition) ||
               _rotation.AllowHandle(node, target, definition) ||
               _skew.AllowHandle(node, target, definition);
    }

    /// <inheritdoc/>
    protected internal override void BeginNodeInteraction(
        SelectionToolLayerContext context,
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 cursorPosition)
    {
        CaptureDragTransform(target, definition);

        if (_move.AllowHandle(node, target, definition))
        {
            _move.BeginInteraction(node, target, definition, cursorPosition);
            return;
        }

        if (!_hasDragTransform)
            return;

        if (_skew.AllowHandle(node, target, definition))
        {
            _skew.BeginInteraction(node, target, definition, cursorPosition);
            return;
        }

        Point2 localCursorPosition = InverseDragTransform(cursorPosition);

        if (_resize.AllowHandle(node, target, definition))
        {
            _resize.BeginInteraction(node, target, definition, localCursorPosition);
            return;
        }

        if (_rotation.AllowHandle(node, target, definition))
            _rotation.BeginInteraction(node, target, definition, cursorPosition, _dragStartScale);
    }

    /// <inheritdoc/>
    protected internal override void CompleteNodeInteraction()
    {
        _move.CompleteInteraction();
        _resize.CompleteInteraction();
        _rotation.CompleteInteraction();
        _skew.CompleteInteraction();
    }

    /// <inheritdoc/>
    protected internal override void CancelNodeInteraction()
    {
        _move.CancelInteraction();
        _resize.CancelInteraction();
        _rotation.CancelInteraction();
        _skew.CancelInteraction();
    }

    /// <inheritdoc/>
    protected internal override void EndNodeInteraction()
    {
        _move.EndInteraction();
        _resize.EndInteraction();
        _rotation.EndInteraction();
        _skew.EndInteraction();
        _hasDragTransform = false;
    }

    /// <inheritdoc/>
    protected internal override void OnNodeInteract(
        SelectionToolLayerContext context,
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        IEnumerable<ISelectionTarget2>? otherSelectedTargets,
        IEnumerable<ISelectionTarget2Definition>? otherSelectedTargetDefinitions,
        Point2 cursorPosition,
        Vector2 delta)
    {
        OnNodeInteract(
            context,
            node,
            target,
            definition,
            otherSelectedTargets,
            otherSelectedTargetDefinitions,
            cursorPosition,
            delta,
            false);
    }

    /// <inheritdoc/>
    protected internal override void OnNodeInteract(
        SelectionToolLayerContext context,
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        IEnumerable<ISelectionTarget2>? otherSelectedTargets,
        IEnumerable<ISelectionTarget2Definition>? otherSelectedTargetDefinitions,
        Point2 cursorPosition,
        Vector2 delta,
        bool uniformScale)
    {
        if (_move.AllowHandle(
            node,
            target,
            definition))
        {
            _move.OnNodeInteract(
                context,
                node,
                target,
                definition,
                otherSelectedTargets,
                otherSelectedTargetDefinitions,
                cursorPosition);

            return;
        }

        if (!_hasDragTransform)
            return;

        if (_skew.AllowHandle(node, target, definition))
        {
            _skew.OnNodeInteract(context, node, target, definition, cursorPosition);
            return;
        }

        Point2 localCursorPosition = InverseDragTransform(cursorPosition);

        if (_resize.AllowHandle(
            node,
            target,
            definition))
        {
            if (!_resize.OnNodeInteract(
                context,
                node,
                target,
                definition,
                localCursorPosition,
                out var originOffset,
                out var oldSize,
                out var newSize,
                uniformScale))
            {
                return;
            }

            Vector2 positionOffset = TransformResizeOffset(
                originOffset,
                oldSize,
                newSize,
                target,
                definition);

            ApplyPositionOffset(
                positionOffset,
                target,
                definition);

            if (target is ISelectionResizable2 resizable)
                resizable.OnResize(SelectionTransformState.Changed);

            return;
        }

        if (_rotation.AllowHandle(
            node,
            target,
            definition))
        {
            _rotation.OnNodeInteract(
                context,
                node,
                target,
                definition,
                cursorPosition,
                InverseDragRotation(cursorPosition));
        }
    }

    /// <inheritdoc/>
    protected internal override Point2 Transform(
        Point2 point,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        GetRotation(target, definition, out var size, out var rotation, out var pivot);
        Vector2 skew = GetSkew(target, definition);
        Vector2 scale = GetScale(target, definition, skew);
        Vector2 pivotPosition = GetScaledPivot(size, pivot, scale);

        return new Point2(pivotPosition + Rotate(ApplySkew(point.ToVector2() * scale, skew) - pivotPosition, rotation));
    }

    /// <inheritdoc/>
    protected internal override Point2 InverseTransform(
        Point2 point,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        GetRotation(target, definition, out var size, out var rotation, out var pivot);
        Vector2 skew = GetSkew(target, definition);
        Vector2 scale = GetScale(target, definition, skew);

        if (!IsInvertible(scale, skew))
            return new Point2(float.NaN);

        Vector2 pivotPosition = GetScaledPivot(size, pivot, scale);
        Vector2 unrotated = pivotPosition + Rotate(point.ToVector2() - pivotPosition, -rotation);
        return new Point2(RemoveSkew(unrotated, skew) / scale);
    }

    /// <inheritdoc/>
    protected internal override Vector2 TransformResizeOffset(
        Vector2 offset,
        Size2 oldSize,
        Size2 newSize,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        GetRotation(target, definition, out _, out var rotation, out var pivot);
        Vector2 skew = GetSkew(target, definition);
        Vector2 scale = GetScale(target, definition, skew);
        Vector2 pivotDelta = GetScaledPivot(oldSize, pivot, scale) - GetScaledPivot(newSize, pivot, scale);

        return Rotate(ApplySkew(offset * scale, skew), rotation) + pivotDelta - Rotate(pivotDelta, rotation);
    }

    /// <inheritdoc/>
    protected internal override bool HitTestNode(
        Point2 position,
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 nodeWorldPosition)
    {
        if (!AllowHandle(node, target, definition))
            return false;

        if (!ReferenceEquals(node, _move.Node))
        {
            return base.HitTestNode(
                position,
                node,
                target,
                definition,
                nodeWorldPosition);
        }

        Point2 targetPosition = GetPosition(
            target,
            definition);

        Vector2 positionOffset =
            position -
            targetPosition;

        Point2 localPosition = InverseTransform(
            new Point2(positionOffset),
            target,
            definition);

        return localPosition.X >= node.Position.X &&
               localPosition.X <= node.Position.X + node.Size.Width &&
               localPosition.Y >= node.Position.Y &&
               localPosition.Y <= node.Position.Y + node.Size.Height;
    }

    /// <summary>
    /// Captures the original transformation for stable local cursor conversion during a drag.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    private void CaptureDragTransform(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        _dragStartPosition = GetPosition(
            target,
            definition);

        GetRotation(
            target,
            definition,
            out _dragStartSize,
            out _dragStartRotation,
            out _dragStartPivot);

        _dragStartSkew = GetSkew(target, definition);
        _dragStartScale = GetScale(target, definition, _dragStartSkew);
        _hasDragTransform = IsInvertible(_dragStartScale, _dragStartSkew) && float.IsFinite(_dragStartRotation);
    }

    /// <summary>
    /// Converts the world cursor into the unscaled and unskewed drag-start coordinate space.
    /// </summary>
    /// <param name="worldPosition">The world-space cursor position.</param>
    /// <returns>The original target-local coordinates.</returns>
    private Point2 InverseDragTransform(Point2 worldPosition)
    {
        return new Point2(RemoveSkew(InverseDragRotation(worldPosition).ToVector2(), _dragStartSkew) / _dragStartScale);
    }

    /// <summary>
    /// Removes the original translation and rotation without removing shear or scale.
    /// </summary>
    /// <param name="worldPosition">The world-space cursor position.</param>
    /// <returns>The cursor in the scaled rotation-pivot coordinate space.</returns>
    private Point2 InverseDragRotation(Point2 worldPosition)
    {
        Vector2 pivot = GetScaledPivot(_dragStartSize, _dragStartPivot, _dragStartScale);
        Vector2 relative = worldPosition - _dragStartPosition - pivot;
        return new Point2(pivot + Rotate(relative, -_dragStartRotation));
    }

    /// <summary>
    /// Gets the effective shear factors of the selection.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns>The horizontal and vertical shear factors, or zero when absent.</returns>
    private static Vector2 GetSkew(ISelectionTarget2? target, ISelectionTarget2Definition? definition)
    {
        return (definition as IReadOnlyTransformSkew2)?.Skew ?? (target as IReadOnlyTransformSkew2)?.Skew ?? Vector2.Zero;
    }

    /// <summary>
    /// Gets scale for shear-aware selections while retaining the legacy coordinate convention for other targets.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="skew">The current shear factors.</param>
    /// <returns>The effective scale, or unit scale for legacy selections.</returns>
    private static Vector2 GetScale(ISelectionTarget2? target, ISelectionTarget2Definition? definition, Vector2 skew)
    {
        if (skew == Vector2.Zero && target is not ISelectionSkewable2 && definition is not ISelectionSkewable2Definition)
            return Vector2.One;

        return (definition as ISelectionScalable2Definition)?.Scale ?? (target as ISelectionScalable2)?.Scale ?? Vector2.One;
    }

    /// <summary>
    /// Determines whether the scale and shear can be inverted safely.
    /// </summary>
    /// <param name="scale">The effective scale factors.</param>
    /// <param name="skew">The shear factors.</param>
    /// <returns>Whether both transformations are finite and nondegenerate.</returns>
    private static bool IsInvertible(Vector2 scale, Vector2 skew)
    {
        float determinant = 1f - skew.X * skew.Y;
        return float.IsFinite(scale.X) && float.IsFinite(scale.Y) &&
            MathF.Abs(scale.X) > 1e-6f && MathF.Abs(scale.Y) > 1e-6f &&
            float.IsFinite(determinant) && MathF.Abs(determinant) > 1e-6f;
    }

    /// <summary>
    /// Calculates the scaled pivot before applying shear or rotation.
    /// </summary>
    /// <param name="size">The original target size.</param>
    /// <param name="pivot">The normalized pivot.</param>
    /// <param name="scale">The effective scale.</param>
    /// <returns>The pivot in scaled local coordinates.</returns>
    private static Vector2 GetScaledPivot(Size2 size, Point2 pivot, Vector2 scale)
    {
        return size.ToVector2() * scale * pivot.ToVector2();
    }

    /// <summary>
    /// Applies horizontal and vertical shear using the rendering matrix convention.
    /// </summary>
    /// <param name="point">The scaled local point.</param>
    /// <param name="skew">The horizontal and vertical shear factors.</param>
    /// <returns>The sheared point.</returns>
    private static Vector2 ApplySkew(Vector2 point, Vector2 skew)
    {
        return skew == Vector2.Zero ? point : Vector2.Transform(point, MatrixUtils.CreateSkew(skew.X, skew.Y));
    }

    /// <summary>
    /// Removes horizontal and vertical shear from a point.
    /// </summary>
    /// <param name="point">The sheared point.</param>
    /// <param name="skew">The finite and invertible shear factors.</param>
    /// <returns>The unsheared point.</returns>
    private static Vector2 RemoveSkew(Vector2 point, Vector2 skew)
    {
        if (skew == Vector2.Zero)
            return point;

        float determinant = 1f - skew.X * skew.Y;
        return new Vector2(point.X - skew.X * point.Y, point.Y - skew.Y * point.X) / determinant;
    }

    /// <summary>
    /// Rotates a vector around the local origin.
    /// </summary>
    /// <param name="point">The vector to rotate.</param>
    /// <param name="rotation">The rotation in radians.</param>
    /// <returns>The rotated vector.</returns>
    private static Vector2 Rotate(Vector2 point, float rotation)
    {
        float cos = MathF.Cos(rotation);
        float sin = MathF.Sin(rotation);
        return new Vector2(point.X * cos - point.Y * sin, point.X * sin + point.Y * cos);
    }

    /// <summary>
    /// Gets the target position used by world-space interactions.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns>The target position, or zero when absent.</returns>
    private static Point2 GetPosition(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        if (definition is ISelectionMovable2Definition movableDefinition)
            return movableDefinition.Position;

        if (target is ISelectionMovable2 movable)
            return movable.Position;

        return Point2.Zero;
    }

    /// <summary>
    /// Gets the original target size, rotation, and normalized rotation pivot.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="size">Receives the unscaled size.</param>
    /// <param name="rotation">Receives the rotation in radians.</param>
    /// <param name="pivot">Receives the normalized pivot.</param>
    private static void GetRotation(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        out Size2 size,
        out float rotation,
        out Point2 pivot)
    {
        size = definition?.Size ?? target?.Size ?? Size2.Zero;
        rotation = 0f;
        pivot = new Point2(0.5f);

        if (definition is ISelectionRotatable2Definition rotatableDefinition)
        {
            rotation = rotatableDefinition.Rotation;
            pivot = rotatableDefinition.RotationPivot;
        }
        else if (target is ISelectionRotatable2 rotatable)
        {
            rotation = rotatable.Rotation;
            pivot = rotatable.RotationPivot;
        }
    }

    /// <summary>
    /// Applies a transformed resize-origin offset to a movable selection.
    /// </summary>
    /// <param name="offset">The position displacement in world coordinates.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    private static void ApplyPositionOffset(
        Vector2 offset,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        if (definition is ISelectionMovable2Definition definitionMovable)
        {
            definitionMovable.Position += offset;
            return;
        }

        if (target is ISelectionMovable2 movable && movable.AllowMove)
        {
            if (target.Definition is not ISelectionMovable2Definition movableDefinition)
                throw new InvalidOperationException($"The movable selection target requires an '{nameof(ISelectionMovable2Definition)}' definition.");

            movableDefinition.Position = movable.CoercePosition(movableDefinition.Position + offset);
        }
    }
}

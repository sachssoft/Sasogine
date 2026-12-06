using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides horizontal and vertical skew interaction behavior for selection tool layers.
/// </summary>
internal sealed class SelectionToolSkewHelper
{
    /// <summary>The handle at the bottom edge.</summary>
    private readonly SelectionToolNode _bottomNode;

    /// <summary>The handle at the left edge.</summary>
    private readonly SelectionToolNode _leftNode;

    /// <summary>The handle at the right edge.</summary>
    private readonly SelectionToolNode _rightNode;

    /// <summary>The handle at the top edge.</summary>
    private readonly SelectionToolNode _topNode;

    /// <summary>All skew interaction handles.</summary>
    private readonly SelectionToolNode[] _nodes;

    /// <summary>The position definition used to keep the opposite edge stationary.</summary>
    private ISelectionMovable2Definition? _positionDefinition;

    /// <summary>The runtime target receiving skew notifications.</summary>
    private ISelectionSkewable2? _interactionTarget;

    /// <summary>The definition being skewed.</summary>
    private ISelectionSkewable2Definition? _skewDefinition;

    /// <summary>The cursor position captured in world space.</summary>
    private Point2 _dragStartCursorPosition;

    /// <summary>The original target position.</summary>
    private Point2 _dragStartPosition;

    /// <summary>The actively dragged handle.</summary>
    private SelectionToolNode? _dragNode;

    /// <summary>The original size after applying scale.</summary>
    private Vector2 _dragStartScaledSize;

    /// <summary>The original horizontal and vertical skew factors.</summary>
    private Vector2 _dragStartSkew;

    /// <summary>The rotation captured at the beginning of the interaction.</summary>
    private float _dragStartRotation;

    /// <summary>
    /// Initializes a new instance of the <see cref="SelectionToolSkewHelper"/> class.
    /// </summary>
    public SelectionToolSkewHelper()
    {
        _topNode = CreateNode(SelectionToolNodeShape.SkewHorizontal);
        _bottomNode = CreateNode(SelectionToolNodeShape.SkewHorizontal);
        _leftNode = CreateNode(SelectionToolNodeShape.SkewVertical);
        _rightNode = CreateNode(SelectionToolNodeShape.SkewVertical);
        _nodes = [_topNode, _bottomNode, _leftNode, _rightNode];
    }

    /// <summary>
    /// Gets the skew interaction nodes.
    /// </summary>
    public IEnumerable<SelectionToolNode> Nodes => _nodes;

    /// <summary>
    /// Updates the local positions and sizes of the skew handles.
    /// </summary>
    /// <param name="context">The selection tool layer context.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    public void OnTargetInvalidated(SelectionToolLayerContext context, ISelectionTarget2? target, ISelectionTarget2Definition? definition)
    {
        Size2 size = definition?.Size ?? target?.Size ?? Size2.Zero;
        float handleSize = context.HandleSize * 1.5f;
        float halfHandleSize = handleSize / 2f;
        float offset = context.HandleSize * 2f;
        var nodeSize = new Size2(handleSize);

        foreach (var node in _nodes)
            node.Size = nodeSize;

        _topNode.Position = new Point2(size.Width / 2f - halfHandleSize, -offset - halfHandleSize);
        _bottomNode.Position = new Point2(size.Width / 2f - halfHandleSize, size.Height + offset - halfHandleSize);
        _leftNode.Position = new Point2(-offset - halfHandleSize, size.Height / 2f - halfHandleSize);
        _rightNode.Position = new Point2(size.Width + offset - halfHandleSize, size.Height / 2f - halfHandleSize);
    }

    /// <summary>
    /// Determines whether a skew handle can be manipulated for the specified selection.
    /// </summary>
    /// <param name="node">The handle to evaluate.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns>Whether the handle is supported and the transform is valid.</returns>
    public bool AllowHandle(SelectionToolNode node, ISelectionTarget2? target, ISelectionTarget2Definition? definition)
    {
        if (target?.IsLocked == true || definition?.IsLocked == true || target?.Definition is ISelectionTarget2Definition { IsLocked: true })
            return false;

        if (target != null && target is not ISelectionSkewable2 { AllowSkew: true })
            return false;

        if (GetSkewDefinition(target, definition) is not { } skewDefinition || !IsValidSkew(skewDefinition.Skew))
            return false;

        bool horizontal = IsHorizontal(node);

        if (!horizontal && !ReferenceEquals(node, _leftNode) && !ReferenceEquals(node, _rightNode))
            return false;

        if (RequiresPositionOffset(node) && (GetPositionDefinition(target, definition) == null ||
            (target != null && target is not ISelectionMovable2 { AllowMove: true })))
        {
            return false;
        }

        Vector2 size = GetScaledSize(target, definition);
        return IsFinite(size) && MathF.Abs(size.X) > 1e-6f && MathF.Abs(size.Y) > 1e-6f;
    }

    /// <summary>
    /// Begins a skew interaction and captures the original transform.
    /// </summary>
    /// <param name="node">The handle being manipulated.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="cursorPosition">The initial cursor position in world space.</param>
    public void BeginInteraction(SelectionToolNode node, ISelectionTarget2? target, ISelectionTarget2Definition? definition, Point2 cursorPosition)
    {
        if (_dragNode != null || !AllowHandle(node, target, definition) || !IsFinite(cursorPosition.ToVector2()))
            return;

        float rotation = (definition as ISelectionRotatable2Definition)?.Rotation ??
            (target as ISelectionRotatable2)?.Rotation ?? 0f;
        var positionDefinition = RequiresPositionOffset(node) ? GetPositionDefinition(target, definition) : null;
        Point2 position = positionDefinition?.Position ?? Point2.Zero;

        if (!float.IsFinite(rotation) || !IsFinite(position.ToVector2()))
            return;

        _skewDefinition = GetSkewDefinition(target, definition)!;
        _positionDefinition = positionDefinition;
        _dragStartSkew = _skewDefinition.Skew;
        _dragStartPosition = position;
        _dragStartRotation = rotation;
        _dragStartScaledSize = GetScaledSize(target, definition);
        _dragStartCursorPosition = cursorPosition;
        _dragNode = node;
        _interactionTarget = target as ISelectionSkewable2;
        _interactionTarget?.OnSkew(SelectionTransformState.Started);
    }

    /// <summary>
    /// Updates the skew from the cursor displacement relative to the original transform.
    /// </summary>
    /// <param name="context">The selection tool layer context.</param>
    /// <param name="node">The handle being manipulated.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="cursorPosition">The current cursor position in world space.</param>
    /// <returns>Whether the skew or position has changed.</returns>
    public bool OnNodeInteract(SelectionToolLayerContext context, SelectionToolNode node, ISelectionTarget2? target,
        ISelectionTarget2Definition? definition, Point2 cursorPosition)
    {
        if (_skewDefinition == null || !ReferenceEquals(_dragNode, node) ||
            !ReferenceEquals(_skewDefinition, GetSkewDefinition(target, definition)) ||
            !ReferenceEquals(_interactionTarget, target) || !AllowHandle(node, target, definition))
        {
            return false;
        }

        Vector2 offset = Vector2.Transform(cursorPosition - _dragStartCursorPosition, Matrix.CreateRotationZ(-_dragStartRotation));
        bool horizontal = IsHorizontal(node);
        bool offsetPosition = RequiresPositionOffset(node);
        float displacement = horizontal ? offset.X : offset.Y;

        if (context.EnableGridSnap)
        {
            float step = horizontal ? context.GridSnapStep.Width : context.GridSnapStep.Height;

            if (float.IsFinite(step) && step > 0f)
                displacement = MathF.Round(displacement / step, MidpointRounding.AwayFromZero) * step;
        }

        float direction = offsetPosition ? -1f : 1f;
        Vector2 skew = _dragStartSkew;

        if (horizontal)
            skew.X += direction * displacement / _dragStartScaledSize.Y;
        else
            skew.Y += direction * displacement / _dragStartScaledSize.X;

        if (!IsValidSkew(skew))
            return false;

        if (_interactionTarget != null)
            skew = _interactionTarget.CoerceSkew(skew);

        if (!IsValidSkew(skew) || MathF.Sign(1f - skew.X * skew.Y) != MathF.Sign(1f - _dragStartSkew.X * _dragStartSkew.Y))
            return false;

        // A single handle changes only its own shear axis. Reject coupled coercion
        // because it would move the edge that the interaction must keep fixed.
        if (horizontal ? skew.Y != _dragStartSkew.Y : skew.X != _dragStartSkew.X)
            return false;

        Point2 position = _dragStartPosition;

        if (_positionDefinition != null)
        {
            Vector2 difference = skew - _dragStartSkew;
            var compensation = new Vector2(-difference.X * _dragStartScaledSize.Y, -difference.Y * _dragStartScaledSize.X);
            position += Vector2.Transform(compensation, Matrix.CreateRotationZ(_dragStartRotation));

            if (target is ISelectionMovable2 movable)
                position = movable.CoercePosition(position);

            if (!IsFinite(position.ToVector2()))
                return false;
        }

        bool positionChanged = _positionDefinition != null && _positionDefinition.Position != position;

        if (skew == _skewDefinition.Skew && !positionChanged)
            return false;

        _skewDefinition.Skew = skew;

        if (positionChanged)
            _positionDefinition!.Position = position;

        _interactionTarget?.OnSkew(SelectionTransformState.Changed);
        return true;
    }

    /// <summary>
    /// Completes the active skew interaction.
    /// </summary>
    public void CompleteInteraction()
    {
        if (_dragNode != null)
            _interactionTarget?.OnSkew(SelectionTransformState.Completed);
    }

    /// <summary>
    /// Restores the original transform and cancels the active skew interaction.
    /// </summary>
    public void CancelInteraction()
    {
        if (_dragNode == null || _skewDefinition == null)
            return;

        _skewDefinition.Skew = _dragStartSkew;

        if (_positionDefinition != null)
            _positionDefinition.Position = _dragStartPosition;

        _interactionTarget?.OnSkew(SelectionTransformState.Cancelled);
    }

    /// <summary>
    /// Clears the active skew interaction state.
    /// </summary>
    public void EndInteraction()
    {
        _dragNode = null;
        _skewDefinition = null;
        _positionDefinition = null;
        _interactionTarget = null;
    }

    /// <summary>
    /// Determines whether the handle changes the horizontal shear factor.
    /// </summary>
    /// <param name="node">The handle to evaluate.</param>
    /// <returns>Whether the handle belongs to the top or bottom edge.</returns>
    private bool IsHorizontal(SelectionToolNode node)
    {
        return ReferenceEquals(node, _topNode) || ReferenceEquals(node, _bottomNode);
    }

    /// <summary>
    /// Determines whether skewing from the handle requires position compensation.
    /// </summary>
    /// <param name="node">The handle to evaluate.</param>
    /// <returns>Whether the handle belongs to the top or left edge.</returns>
    private bool RequiresPositionOffset(SelectionToolNode node)
    {
        return ReferenceEquals(node, _topNode) || ReferenceEquals(node, _leftNode);
    }

    /// <summary>
    /// Gets the writable skew definition for the selection.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns>The writable skew definition, or null if unsupported.</returns>
    private static ISelectionSkewable2Definition? GetSkewDefinition(ISelectionTarget2? target, ISelectionTarget2Definition? definition)
    {
        return (definition ?? target?.Definition as ISelectionTarget2Definition) as ISelectionSkewable2Definition;
    }

    /// <summary>
    /// Gets the writable position definition for the selection.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns>The writable position definition, or null if unsupported.</returns>
    private static ISelectionMovable2Definition? GetPositionDefinition(ISelectionTarget2? target, ISelectionTarget2Definition? definition)
    {
        return (definition ?? target?.Definition as ISelectionTarget2Definition) as ISelectionMovable2Definition;
    }

    /// <summary>
    /// Gets the target size after applying its existing scale.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns>The signed width and height in scaled local coordinates.</returns>
    private static Vector2 GetScaledSize(ISelectionTarget2? target, ISelectionTarget2Definition? definition)
    {
        Size2 size = definition?.Size ?? target?.Size ?? Size2.Zero;
        Vector2 scale = (definition as ISelectionScalable2Definition)?.Scale ??
            (target as ISelectionScalable2)?.Scale ?? Vector2.One;
        return size.ToVector2() * scale;
    }

    /// <summary>
    /// Determines whether both vector components are finite.
    /// </summary>
    /// <param name="value">The vector to evaluate.</param>
    /// <returns>Whether both components are finite.</returns>
    private static bool IsFinite(Vector2 value)
    {
        return float.IsFinite(value.X) && float.IsFinite(value.Y);
    }

    /// <summary>
    /// Determines whether a shear transform is finite and invertible.
    /// </summary>
    /// <param name="skew">The horizontal and vertical shear factors.</param>
    /// <returns>Whether the shear determinant is finite and sufficiently far from zero.</returns>
    private static bool IsValidSkew(Vector2 skew)
    {
        float determinant = 1f - skew.X * skew.Y;
        return IsFinite(skew) && float.IsFinite(determinant) && MathF.Abs(determinant) > 1e-6f;
    }

    /// <summary>
    /// Creates a skew interaction handle.
    /// </summary>
    /// <param name="shape">The arrow glyph corresponding to the shear axis.</param>
    /// <returns>The new handle.</returns>
    private static SelectionToolNode CreateNode(SelectionToolNodeShape shape)
    {
        return new SelectionToolNode(shape: shape, isVisible: true)
        {
            HitPadding = 2f
        };
    }
}

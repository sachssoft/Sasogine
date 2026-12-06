using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides rotation and rotation-pivot interaction behavior for selection tool layers.
/// </summary>
internal sealed class SelectionToolRotationHelper
{
    /// <summary>The bottom-left rotation handle.</summary>
    private readonly SelectionToolNode _bottomLeftNode;

    /// <summary>The bottom-right rotation handle.</summary>
    private readonly SelectionToolNode _bottomRightNode;

    /// <summary>The rotation-pivot handle.</summary>
    private readonly SelectionToolNode _pivotNode;

    /// <summary>The top-left rotation handle.</summary>
    private readonly SelectionToolNode _topLeftNode;

    /// <summary>The top-right rotation handle.</summary>
    private readonly SelectionToolNode _topRightNode;

    /// <summary>The four corner rotation handles.</summary>
    private readonly SelectionToolNode[] _rotationNodes;

    /// <summary>Whether a rotation or pivot interaction is active.</summary>
    private bool _isDragging;

    /// <summary>Whether the active interaction edits the pivot.</summary>
    private bool _isPivotInteraction;

    /// <summary>The accumulated rotation displacement.</summary>
    private float _dragAccumulatedAngle;

    /// <summary>The previous cursor angle around the pivot.</summary>
    private float _dragPreviousCursorAngle;

    /// <summary>The rotation captured at the start of the drag.</summary>
    private float _dragStartRotation;

    /// <summary>The runtime target receiving interaction notifications.</summary>
    private ISelectionRotatable2? _interactionTarget;

    /// <summary>The original normalized rotation pivot.</summary>
    private Point2 _dragStartPivot;

    /// <summary>The original world position.</summary>
    private Point2 _dragStartPosition;

    /// <summary>The active interaction node.</summary>
    private SelectionToolNode? _dragNode;

    /// <summary>The signed target dimensions including the effective scale.</summary>
    private Vector2 _dragStartScaledSize;

    /// <summary>
    /// Initializes a new instance of the <see cref="SelectionToolRotationHelper"/> class.
    /// </summary>
    public SelectionToolRotationHelper()
    {
        _topLeftNode = CreateRotationNode();
        _topRightNode = CreateRotationNode();
        _bottomRightNode = CreateRotationNode();
        _bottomLeftNode = CreateRotationNode();

        _pivotNode = new SelectionToolNode(
            shape: SelectionToolNodeShape.Circle,
            isVisible: true)
        {
            HitPadding = 4f
        };

        _rotationNodes =
        [
            _topLeftNode,
            _topRightNode,
            _bottomRightNode,
            _bottomLeftNode
        ];
    }

    /// <summary>
    /// Gets all rotation and pivot interaction nodes.
    /// </summary>
    public IEnumerable<SelectionToolNode> Nodes
    {
        get
        {
            foreach (var node in _rotationNodes)
                yield return node;

            yield return _pivotNode;
        }
    }

    /// <summary>
    /// Gets the rotation pivot interaction node.
    /// </summary>
    public SelectionToolNode PivotNode => _pivotNode;

    /// <summary>
    /// Updates rotation and pivot nodes for the specified target or definition.
    /// </summary>
    /// <param name="context">The current selection tool layer context.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    public void OnTargetInvalidated(
        SelectionToolLayerContext context,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        Size2 targetSize = definition?.Size ?? target?.Size ?? Size2.Zero;
        Point2 pivot = new Point2(0.5f);

        if (definition is ISelectionRotatable2Definition rotatableDefinition)
            pivot = rotatableDefinition.RotationPivot;
        else if (target is ISelectionRotatable2 rotatable)
            pivot = rotatable.RotationPivot;

        float handleSize = context.HandleSize;
        float halfHandleSize = handleSize / 2f;
        float offset = handleSize * 2f;
        var nodeSize = new Size2(handleSize);

        foreach (var node in _rotationNodes)
            node.Size = nodeSize;

        _pivotNode.Size = nodeSize;

        _topLeftNode.Position = new Point2(-offset - halfHandleSize, -offset - halfHandleSize);
        _topRightNode.Position = new Point2(targetSize.Width + offset - halfHandleSize, -offset - halfHandleSize);
        _bottomRightNode.Position = new Point2(targetSize.Width + offset - halfHandleSize, targetSize.Height + offset - halfHandleSize);
        _bottomLeftNode.Position = new Point2(-offset - halfHandleSize, targetSize.Height + offset - halfHandleSize);
        _pivotNode.Position = new Point2(targetSize.Width * pivot.X - halfHandleSize, targetSize.Height * pivot.Y - halfHandleSize);
    }

    /// <summary>
    /// Determines whether the specified rotation or pivot node can be used.
    /// </summary>
    /// <param name="node">The node to evaluate.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <returns><see langword="true"/> if rotation is supported; otherwise, <see langword="false"/>.</returns>
    public bool AllowHandle(
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition)
    {
        if (target?.IsLocked == true || definition?.IsLocked == true)
            return false;

        if (!IsRotationNode(node) && !ReferenceEquals(node, _pivotNode))
            return false;

        if (target != null)
            return target is ISelectionRotatable2 rotatable && rotatable.AllowRotate;

        return definition is ISelectionRotatable2Definition;
    }

    /// <summary>
    /// Begins a rotation or pivot interaction.
    /// </summary>
    /// <param name="node">The node being manipulated.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="cursorPosition">The initial cursor position in world space.</param>
    /// <param name="scale">The effective scale used by the selection layer, or null for unit scale.</param>
    public void BeginInteraction(
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 cursorPosition,
        Vector2? scale = null)
    {
        if (!AllowHandle(node, target, definition))
            return;

        if ((!IsRotationNode(node) && !ReferenceEquals(node, _pivotNode)) ||
            !TryGetTransform(target, definition, out _dragStartPosition, out var size, out _dragStartRotation, out _dragStartPivot))
        {
            return;
        }

        _dragStartScaledSize = size.ToVector2() * (scale ?? Vector2.One);
        _dragNode = node;
        _interactionTarget = target as ISelectionRotatable2;
        _isPivotInteraction = ReferenceEquals(node, _pivotNode);
        _isDragging = true;

        if (_isPivotInteraction)
        {
            _interactionTarget?.OnRotationPivot(SelectionTransformState.Started);
            return;
        }

        Point2 pivotWorldPosition = GetPivotWorldPosition(_dragStartPosition, _dragStartScaledSize, _dragStartPivot);
        Vector2 pivotToCursor = cursorPosition - pivotWorldPosition;

        if (pivotToCursor.LengthSquared() <= float.Epsilon)
        {
            _isDragging = false;
            _dragNode = null;
            _interactionTarget = null;
            return;
        }

        _dragPreviousCursorAngle = MathF.Atan2(pivotToCursor.Y, pivotToCursor.X);
        _dragAccumulatedAngle = 0f;
        _interactionTarget?.OnRotation(SelectionTransformState.Started);
    }

    /// <summary>
    /// Updates the active rotation or pivot interaction.
    /// </summary>
    /// <param name="context">The current selection tool layer context.</param>
    /// <param name="node">The node being manipulated.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="cursorPosition">The current cursor position in world space.</param>
    /// <param name="localCursorPosition">The cursor in the drag-start scaled coordinate space before rotation.</param>
    public void OnNodeInteract(
        SelectionToolLayerContext context,
        SelectionToolNode node,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 cursorPosition,
        Point2 localCursorPosition)
    {
        if (!AllowHandle(node, target, definition) || !_isDragging || !ReferenceEquals(_dragNode, node))
            return;

        if (ReferenceEquals(node, _pivotNode))
        {
            HandlePivot(context, target, definition, localCursorPosition);
            return;
        }

        if (!IsRotationNode(node))
            return;

        Point2 pivotWorldPosition = GetPivotWorldPosition(_dragStartPosition, _dragStartScaledSize, _dragStartPivot);
        Vector2 pivotToCursor = cursorPosition - pivotWorldPosition;

        if (pivotToCursor.LengthSquared() <= float.Epsilon)
            return;

        float cursorAngle = MathF.Atan2(pivotToCursor.Y, pivotToCursor.X);
        _dragAccumulatedAngle += NormalizeAngle(cursorAngle - _dragPreviousCursorAngle);
        _dragPreviousCursorAngle = cursorAngle;

        float rotation = _dragStartRotation + _dragAccumulatedAngle;

        if (context.EnableAngleSnap && context.AngleSnapStep > 0f)
        {
            rotation = MathF.Round(
                rotation / context.AngleSnapStep,
                MidpointRounding.AwayFromZero) * context.AngleSnapStep;
        }

        if (target is ISelectionRotatable2 rotatable)
            rotation = rotatable.CoerceRotation(rotation);

        SetRotation(target, definition, rotation);
        _interactionTarget?.OnRotation(SelectionTransformState.Changed);
    }

    /// <summary>
    /// Completes the current rotation or rotation-pivot interaction.
    /// </summary>
    public void CompleteInteraction()
    {
        if (!_isDragging || _interactionTarget == null)
            return;

        if (_isPivotInteraction)
            _interactionTarget.OnRotationPivot(SelectionTransformState.Completed);
        else
            _interactionTarget.OnRotation(SelectionTransformState.Completed);
    }

    /// <summary>
    /// Cancels the current rotation or rotation-pivot interaction.
    /// </summary>
    public void CancelInteraction()
    {
        if (!_isDragging || _interactionTarget == null)
            return;

        if (_isPivotInteraction)
            _interactionTarget.OnRotationPivot(SelectionTransformState.Cancelled);
        else
            _interactionTarget.OnRotation(SelectionTransformState.Cancelled);
    }

    /// <summary>
    /// Ends the current rotation or pivot interaction and clears its state.
    /// </summary>
    public void EndInteraction()
    {
        _dragNode = null;
        _interactionTarget = null;
        _isPivotInteraction = false;
        _isDragging = false;
    }

    /// <summary>
    /// Updates the normalized rotation pivot and compensates position to preserve geometry.
    /// </summary>
    /// <param name="context">The current selection tool settings.</param>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="localCursorPosition">The cursor in scaled local coordinates before rotation.</param>
    private void HandlePivot(
        SelectionToolLayerContext context,
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 localCursorPosition)
    {
        if (_dragStartScaledSize.X == 0f || _dragStartScaledSize.Y == 0f)
            return;

        Point2 newPivot = new Point2(
            localCursorPosition.X / _dragStartScaledSize.X,
            localCursorPosition.Y / _dragStartScaledSize.Y);

        if (context.EnablePivotSnap)
        {
            if (context.PivotSnapStep.X > 0f)
            {
                newPivot = new Point2(
                    MathF.Round(newPivot.X / context.PivotSnapStep.X, MidpointRounding.AwayFromZero) * context.PivotSnapStep.X,
                    newPivot.Y);
            }

            if (context.PivotSnapStep.Y > 0f)
            {
                newPivot = new Point2(
                    newPivot.X,
                    MathF.Round(newPivot.Y / context.PivotSnapStep.Y, MidpointRounding.AwayFromZero) * context.PivotSnapStep.Y);
            }
        }

        if (target is ISelectionRotatable2 rotatable)
            newPivot = rotatable.CoerceRotationPivot(newPivot);

        Point2 oldPivotPosition = new Point2(
            _dragStartScaledSize.X * _dragStartPivot.X,
            _dragStartScaledSize.Y * _dragStartPivot.Y);

        Point2 newPivotPosition = new Point2(
            _dragStartScaledSize.X * newPivot.X,
            _dragStartScaledSize.Y * newPivot.Y);

        Vector2 pivotDelta = oldPivotPosition - newPivotPosition;
        float cos = MathF.Cos(_dragStartRotation);
        float sin = MathF.Sin(_dragStartRotation);
        Vector2 rotatedPivotDelta = new Vector2(
            pivotDelta.X * cos - pivotDelta.Y * sin,
            pivotDelta.X * sin + pivotDelta.Y * cos);

        Vector2 positionOffset = pivotDelta - rotatedPivotDelta;
        Point2 newPosition = _dragStartPosition + positionOffset;

        if (target is ISelectionMovable2 movable)
            newPosition = movable.CoercePosition(newPosition);

        SetPivot(target, definition, newPivot);
        SetPosition(target, definition, newPosition);
        _interactionTarget?.OnRotationPivot(SelectionTransformState.Changed);
    }

    /// <summary>
    /// Obtains the selected target's original rotation transform.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="position">Receives the world position.</param>
    /// <param name="size">Receives the unscaled target size.</param>
    /// <param name="rotation">Receives the rotation in radians.</param>
    /// <param name="pivot">Receives the normalized pivot.</param>
    /// <returns>Whether the target supports rotation.</returns>
    private static bool TryGetTransform(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        out Point2 position,
        out Size2 size,
        out float rotation,
        out Point2 pivot)
    {
        position = Point2.Zero;
        size = definition?.Size ?? target?.Size ?? Size2.Zero;
        rotation = 0f;
        pivot = new Point2(0.5f);

        if (definition is ISelectionMovable2Definition movableDefinition)
            position = movableDefinition.Position;
        else if (target is ISelectionMovable2 movable)
            position = movable.Position;

        if (definition is ISelectionRotatable2Definition rotatableDefinition)
        {
            rotation = rotatableDefinition.Rotation;
            pivot = rotatableDefinition.RotationPivot;
            return true;
        }

        if (target is ISelectionRotatable2 rotatable && rotatable.AllowRotate)
        {
            rotation = rotatable.Rotation;
            pivot = rotatable.RotationPivot;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Calculates the rotation center in world space.
    /// </summary>
    /// <param name="position">The target position.</param>
    /// <param name="size">The signed scaled dimensions.</param>
    /// <param name="pivot">The normalized pivot.</param>
    /// <returns>The world-space rotation center.</returns>
    private static Point2 GetPivotWorldPosition(Point2 position, Vector2 size, Point2 pivot)
    {
        return position + size * pivot.ToVector2();
    }

    /// <summary>
    /// Normalizes an angle to the interval from negative pi to positive pi.
    /// </summary>
    /// <param name="angle">The angle in radians.</param>
    /// <returns>The normalized angle.</returns>
    private static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI)
            angle -= MathHelper.TwoPi;
        while (angle < -MathF.PI)
            angle += MathHelper.TwoPi;
        return angle;
    }

    /// <summary>
    /// Writes rotation to the selected definition.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="rotation">The rotation in radians.</param>
    private static void SetRotation(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        float rotation)
    {
        if (definition is ISelectionRotatable2Definition rotatableDefinition)
        {
            rotatableDefinition.Rotation = rotation;
            return;
        }

        if (target is ISelectionRotatable2 rotatable && rotatable.AllowRotate)
        {
            if (target.Definition is not ISelectionRotatable2Definition targetDefinition)
                throw new InvalidOperationException($"The rotatable selection target requires an '{nameof(ISelectionRotatable2Definition)}' definition.");

            targetDefinition.Rotation = rotation;
        }
    }

    /// <summary>
    /// Writes the normalized pivot to the selected definition.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="pivot">The normalized rotation pivot.</param>
    private static void SetPivot(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 pivot)
    {
        if (definition is ISelectionRotatable2Definition rotatableDefinition)
        {
            rotatableDefinition.RotationPivot = pivot;
            return;
        }

        if (target is ISelectionRotatable2 rotatable && rotatable.AllowRotate)
        {
            if (target.Definition is not ISelectionRotatable2Definition targetDefinition)
                throw new InvalidOperationException($"The rotatable selection target requires an '{nameof(ISelectionRotatable2Definition)}' definition.");

            targetDefinition.RotationPivot = pivot;
        }
    }

    /// <summary>
    /// Writes the compensated target position to the selected definition.
    /// </summary>
    /// <param name="target">The runtime selection target, if available.</param>
    /// <param name="definition">The selection target definition, if available.</param>
    /// <param name="position">The new world position.</param>
    private static void SetPosition(
        ISelectionTarget2? target,
        ISelectionTarget2Definition? definition,
        Point2 position)
    {
        if (definition is ISelectionMovable2Definition movableDefinition)
        {
            movableDefinition.Position = position;
            return;
        }

        if (target is ISelectionMovable2 movable && movable.AllowMove)
        {
            if (target.Definition is not ISelectionMovable2Definition targetDefinition)
                throw new InvalidOperationException($"The movable selection target requires an '{nameof(ISelectionMovable2Definition)}' definition.");

            targetDefinition.Position = position;
        }
    }

    /// <summary>
    /// Checks whether the node is one of the four corner rotation handles.
    /// </summary>
    /// <param name="node">The node to check.</param>
    /// <returns>Whether the node is a corner rotation handle.</returns>
    private bool IsRotationNode(SelectionToolNode node)
    {
        foreach (var rotationNode in _rotationNodes)
        {
            if (ReferenceEquals(node, rotationNode))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Creates a circular rotation handle.
    /// </summary>
    /// <returns>The new handle.</returns>
    private static SelectionToolNode CreateRotationNode()
    {
        return new SelectionToolNode(
            shape: SelectionToolNodeShape.Circle,
            isVisible: true)
        {
            HitPadding = 4f
        };
    }
}

using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides extension methods for creating transformation matrices
/// from selection targets and definitions.
/// </summary>
public static class SelectionToolExtensions
{
    /// <summary>
    /// Creates a transformation matrix from the selection properties
    /// defined by the specified selection target.
    /// </summary>
    /// <param name="target">
    /// The selection target used to create the transformation matrix.
    /// </param>
    /// <returns>
    /// A transformation matrix containing the target's size, scale,
    /// skew, rotation, rotation pivot, and position.
    /// </returns>
    public static Matrix ToMatrix(
        this ISelectionTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return CreateMatrix(
            target is ISelectionResizable2 resizable
                ? resizable.Size
                : null,
            target is ISelectionScalable2 scalable
                ? scalable.Scale
                : null,
            target is IReadOnlyTransformSkew2 skewable
                ? skewable.Skew
                : null,
            target is ISelectionRotatable2 rotatable
                ? (rotatable.Rotation, rotatable.RotationPivot)
                : null,
            target is ISelectionMovable2 movable
                ? new Point2(movable.Position.X, movable.Position.Y)
                : null);
    }

    /// <summary>
    /// Creates a transformation matrix from the selection properties
    /// defined by the specified engine object.
    /// </summary>
    /// <param name="obj">
    /// The engine object used to create the transformation matrix.
    /// </param>
    /// <returns>
    /// A transformation matrix containing the object's size, scale,
    /// skew, rotation, rotation pivot, and position.
    /// </returns>
    public static Matrix ToMatrix(
        this IEngineObject obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        return CreateMatrix(
            obj is ISelectionResizable2 resizable
                ? resizable.Size
                : null,
            obj is ISelectionScalable2 scalable
                ? scalable.Scale
                : null,
            obj is IReadOnlyTransformSkew2 skewable
                ? skewable.Skew
                : null,
            obj is ISelectionRotatable2 rotatable
                ? (rotatable.Rotation, rotatable.RotationPivot)
                : null,
            obj is ISelectionMovable2 movable
                ? new Point2(movable.Position.X, movable.Position.Y)
                : null);
    }

    /// <summary>
    /// Creates a transformation matrix from the selection properties
    /// defined by the specified definition.
    /// </summary>
    /// <param name="definition">
    /// The definition used to create the transformation matrix.
    /// </param>
    /// <returns>
    /// A transformation matrix containing the definition's size, scale,
    /// skew, rotation, rotation pivot, and position.
    /// </returns>
    public static Matrix ToMatrix(
        this IDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return CreateMatrix(
            definition is ISelectionResizable2Definition resizable
                ? resizable.Size
                : null,
            definition is ISelectionScalable2Definition scalable
                ? scalable.Scale
                : null,
            definition is IReadOnlyTransformSkew2 skewable
                ? skewable.Skew
                : null,
            definition is ISelectionRotatable2Definition rotatable
                ? (rotatable.Rotation, rotatable.RotationPivot)
                : null,
            definition is ISelectionMovable2Definition movable
                ? new Point2(movable.Position.X, movable.Position.Y)
                : null);
    }

    /// <summary>
    /// Creates a transformation matrix from the selection properties
    /// defined by the specified selection target definition.
    /// </summary>
    /// <param name="definition">
    /// The selection target definition used to create the transformation matrix.
    /// </param>
    /// <returns>
    /// A transformation matrix containing the definition's size, scale,
    /// skew, rotation, rotation pivot, and position.
    /// </returns>
    public static Matrix ToMatrix(
        this ISelectionTargetDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return CreateMatrix(
            definition is ISelectionResizable2Definition resizable
                ? resizable.Size
                : null,
            definition is ISelectionScalable2Definition scalable
                ? scalable.Scale
                : null,
            definition is IReadOnlyTransformSkew2 skewable
                ? skewable.Skew
                : null,
            definition is ISelectionRotatable2Definition rotatable
                ? (rotatable.Rotation, rotatable.RotationPivot)
                : null,
            definition is ISelectionMovable2Definition movable
                ? new Point2(movable.Position.X, movable.Position.Y)
                : null);
    }

    /// <summary>
    /// Fits the position and size of the specified selection target definition
    /// to the supplied world-space geometry while preserving its scale,
    /// skew, rotation, and normalized rotation pivot.
    /// </summary>
    /// <param name="definition">
    /// The selection target definition whose position and size are updated.
    /// </param>
    /// <param name="polygons">
    /// The world-space vertices used to calculate the fitted selection bounds.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when at least one vertex was available and the
    /// definition could be fitted; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool FitBoundsPreserveRotation(
        this ISelectionTarget2Definition definition,
        IEnumerable<IReadOnlyList<Vector2>> polygons)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(polygons);

        if (definition is not ISelectionMovable2Definition movable ||
            definition is not ISelectionResizable2Definition resizable)
        {
            return false;
        }

        Vector2 scale = definition is ISelectionScalable2Definition scalable
            ? scalable.Scale
            : Vector2.One;

        if (!float.IsFinite(scale.X) || !float.IsFinite(scale.Y) ||
            MathF.Abs(scale.X) <= float.Epsilon || MathF.Abs(scale.Y) <= float.Epsilon)
        {
            return false;
        }

        float rotation = 0f;
        Point2 rotationPivot = Point2.Zero;

        if (definition is ISelectionRotatable2Definition rotatable)
        {
            rotation = rotatable.Rotation;
            rotationPivot = rotatable.RotationPivot;
        }

        Vector2 skew = definition is IReadOnlyTransformSkew2 skewable
            ? skewable.Skew
            : Vector2.Zero;

        Matrix rotationMatrix = Matrix.CreateRotationZ(rotation);
        Matrix linearTransform = rotationMatrix;
        Matrix inverseLinearTransform = Matrix.CreateRotationZ(-rotation);

        if (skew != Vector2.Zero)
        {
            if (!float.IsFinite(skew.X) || !float.IsFinite(skew.Y))
                return false;

            linearTransform = MatrixUtils.CreateSkew(skew.X, skew.Y) * rotationMatrix;
            float determinant = linearTransform.Determinant();

            if (!float.IsFinite(determinant) || MathF.Abs(determinant) <= 1e-6f)
                return false;

            inverseLinearTransform = Matrix.Invert(linearTransform);
        }

        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        bool hasVertex = false;

        foreach (var polygon in polygons)
        {
            if (polygon == null)
                continue;

            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 point = Vector2.Transform(
                    polygon[i],
                    inverseLinearTransform);

                if (!float.IsFinite(point.X) || !float.IsFinite(point.Y))
                    return false;

                minX = MathF.Min(minX, point.X);
                minY = MathF.Min(minY, point.Y);
                maxX = MathF.Max(maxX, point.X);
                maxY = MathF.Max(maxY, point.Y);
                hasVertex = true;
            }
        }

        if (!hasVertex)
            return false;

        float width = (maxX - minX) / MathF.Abs(scale.X);
        float height = (maxY - minY) / MathF.Abs(scale.Y);

        if (!float.IsFinite(width) || !float.IsFinite(height))
            return false;

        var size = new Size2(width, height);

        Vector2 scaledPivot = new Vector2(
            width * scale.X * rotationPivot.X,
            height * scale.Y * rotationPivot.Y);

        Vector2 localOrigin = new Vector2(
            scale.X >= 0f ? minX : maxX,
            scale.Y >= 0f ? minY : maxY);

        // The inverse linear transform removes skew and rotation before fitting.
        // Only rotation moves the scaled pivot in the existing matrix convention.
        Vector2 position = skew == Vector2.Zero
            ? Vector2.Transform(localOrigin + scaledPivot, rotationMatrix) - scaledPivot
            : Vector2.Transform(localOrigin, linearTransform) +
                Vector2.Transform(scaledPivot, rotationMatrix) - scaledPivot;

        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
            return false;

        resizable.Size = size;
        movable.Position = new Point2(position.X, position.Y);
        return true;
    }

    /// <summary>
    /// Creates a transformation matrix from the specified selection properties.
    /// </summary>
    /// <param name="size">
    /// The size of the selection target.
    /// </param>
    /// <param name="scale">
    /// The scale applied to the selection target.
    /// </param>
    /// <param name="skew">
    /// The horizontal and vertical shear factors applied before rotation.
    /// </param>
    /// <param name="rotation">
    /// The rotation and normalized rotation pivot of the selection target.
    /// </param>
    /// <param name="position">
    /// The position of the selection target.
    /// </param>
    /// <returns>
    /// The resulting transformation matrix.
    /// </returns>
    private static Matrix CreateMatrix(
        Size2? size,
        Vector2? scale,
        Vector2? skew,
        (float Rotation, Point2 Pivot)? rotation,
        Point2? position)
    {
        var matrix = Matrix.Identity;

        var actualSize = size.HasValue
            ? size.Value.ToVector2()
            : Vector2.One;

        if (size.HasValue)
        {
            matrix *= Matrix.CreateScale(
                new Vector3(
                    size.Value.Width,
                    size.Value.Height,
                    1f));
        }

        if (scale.HasValue)
        {
            matrix *= Matrix.CreateScale(
                new Vector3(
                    scale.Value,
                    1f));

            actualSize *= scale.Value;
        }

        if (skew.HasValue && skew.Value != Vector2.Zero)
            matrix *= MatrixUtils.CreateSkew(skew.Value.X, skew.Value.Y);

        if (rotation.HasValue)
        {
            var pivot =
                actualSize *
                rotation.Value.Pivot.ToVector2();

            matrix *= Matrix.CreateTranslation(
                new Vector3(
                    -pivot,
                    0f));

            matrix *= Matrix.CreateRotationZ(
                rotation.Value.Rotation);

            matrix *= Matrix.CreateTranslation(
                new Vector3(
                    pivot,
                    0f));
        }

        if (position.HasValue)
        {
            matrix *= Matrix.CreateTranslation(
                new Vector3(
                    position.Value.ToVector2(),
                    0f));
        }

        return matrix;
    }
}

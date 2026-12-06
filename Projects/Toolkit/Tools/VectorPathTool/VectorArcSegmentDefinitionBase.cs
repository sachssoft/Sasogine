using Microsoft.Xna.Framework;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Defines the affine curve basis shared by circular and elliptical arc segments.
/// </summary>
/// <remarks>
/// Control nodes remain in world coordinates. The basis permits an arc to retain
/// its original curve under shear, nonuniform scaling, rotation, and reflection.
/// Older definitions without a basis use the identity transform.
/// </remarks>
public abstract class VectorArcSegmentDefinitionBase : VectorSegmentDefinition
{
    /// <summary>
    /// Gets or sets the transformed local x axis of the curve.
    /// </summary>
    [Browsable(false)]
    public Point2 CurveAxisX
    {
        get;
        set;
    } = new Point2(1f, 0f);

    /// <summary>
    /// Gets or sets the transformed local y axis of the curve.
    /// </summary>
    [Browsable(false)]
    public Point2 CurveAxisY
    {
        get;
        set;
    } = new Point2(0f, 1f);

    /// <summary>
    /// Creates the linear transformation from the persisted curve axes.
    /// </summary>
    /// <returns>The invertible curve basis, or identity for invalid data.</returns>
    internal Matrix GetCurveTransform()
    {
        var matrix = Matrix.Identity;
        matrix.M11 = CurveAxisX.X;
        matrix.M12 = CurveAxisX.Y;
        matrix.M21 = CurveAxisY.X;
        matrix.M22 = CurveAxisY.Y;
        return IsValidCurveTransform(matrix) ? matrix : Matrix.Identity;
    }

    /// <summary>
    /// Stores the linear components of a validated curve transform.
    /// </summary>
    /// <param name="transform">The invertible two-dimensional curve basis.</param>
    internal void SetCurveTransform(Matrix transform)
    {
        CurveAxisX = new Point2(transform.M11, transform.M12);
        CurveAxisY = new Point2(transform.M21, transform.M22);
    }

    /// <summary>
    /// Determines whether the curve basis can be inverted without introducing invalid coordinates.
    /// </summary>
    /// <param name="transform">The curve basis to check.</param>
    /// <returns>Whether all linear components and the inverse determinant are finite.</returns>
    internal static bool IsValidCurveTransform(Matrix transform)
    {
        float determinant = transform.M11 * transform.M22 - transform.M12 * transform.M21;
        return float.IsFinite(transform.M11) && float.IsFinite(transform.M12) &&
            float.IsFinite(transform.M21) && float.IsFinite(transform.M22) &&
            float.IsFinite(determinant) && determinant != 0f && float.IsFinite(1f / determinant) &&
            float.IsFinite(transform.M11 / determinant) && float.IsFinite(transform.M12 / determinant) &&
            float.IsFinite(transform.M21 / determinant) && float.IsFinite(transform.M22 / determinant);
    }

    /// <summary>
    /// Converts the requested world-space sampling distance to a conservative curve-space distance.
    /// </summary>
    /// <param name="sampleLength">The requested world-space sampling length.</param>
    /// <param name="transform">The linear curve basis.</param>
    /// <returns>The curve-space sampling length.</returns>
    internal static float GetCurveSampleLength(float sampleLength, Matrix transform)
    {
        if (transform == Matrix.Identity)
            return sampleLength;

        // The largest singular value bounds the length of every transformed tangent.
        double a = (double)transform.M11 * transform.M11 + (double)transform.M12 * transform.M12;
        double b = (double)transform.M21 * transform.M21 + (double)transform.M22 * transform.M22;
        double c = (double)transform.M11 * transform.M21 + (double)transform.M12 * transform.M22;
        double stretch = Math.Sqrt((a + b + Math.Sqrt((a - b) * (a - b) + 4d * c * c)) / 2d);
        return (float)Math.Clamp(sampleLength / stretch, float.Epsilon, float.MaxValue);
    }

    /// <summary>
    /// Maps sampled local curve points back to the world coordinates of the arc.
    /// </summary>
    /// <param name="vertices">The sampled points to transform in place.</param>
    /// <param name="origin">The world-space start point used as local origin.</param>
    /// <param name="transform">The curve basis used when sampling.</param>
    internal static void TransformCurveVertices(Point2[] vertices, Point2 origin, Matrix transform)
    {
        if (transform == Matrix.Identity)
            return;

        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = origin + Vector2.Transform(vertices[i].ToVector2(), transform);
    }
}

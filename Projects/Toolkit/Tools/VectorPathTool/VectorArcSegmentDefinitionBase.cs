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
}

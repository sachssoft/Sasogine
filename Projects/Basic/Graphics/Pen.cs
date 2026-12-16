using System;
using Sachssoft.Engine.Graphics.Paints;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Defines the paint and geometry settings used to render a shape stroke.
/// </summary>
public sealed class Pen
{
    /// <summary>
    /// Initializes a new pen.
    /// </summary>
    /// <param name="paint">The paint used to render the stroke.</param>
    /// <param name="thickness">The stroke thickness.</param>
    public Pen(ShapePaint paint, float thickness = 1f)
    {
        Paint = paint ?? throw new ArgumentNullException(nameof(paint));
        Thickness = thickness;
    }

    /// <summary>
    /// Gets or sets the paint used to render the stroke.
    /// </summary>
    public ShapePaint Paint
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the stroke thickness.
    /// </summary>
    public float Thickness
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the join style used between connected segments.
    /// </summary>
    public LineJoin Join
    {
        get;
        set;
    } = LineJoin.Miter;

    /// <summary>
    /// Gets or sets the cap style used at open stroke endpoints.
    /// </summary>
    public LineCap Cap
    {
        get;
        set;
    } = LineCap.Butt;
}

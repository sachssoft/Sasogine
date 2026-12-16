
namespace Sachssoft.Engine.Graphics.Paints;

/// <summary>
/// Defines the coordinate space used by a <see cref="ShapePaint"/> to evaluate
/// paint-specific vertex data.
/// </summary>
public enum PaintCoordinateSpace
{
    /// <summary>
    /// Uses normalized shape coordinates in the range <c>0</c> through <c>1</c>.
    /// </summary>
    Normalized,

    /// <summary>
    /// Uses the untransformed local coordinates of the shape.
    /// </summary>
    Local,

    /// <summary>
    /// Uses the transformed world coordinates of the generated geometry.
    /// </summary>
    World
}

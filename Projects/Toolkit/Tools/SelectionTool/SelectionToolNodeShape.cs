namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Specifies the visual shape used to represent a selection tool interaction node.
/// </summary>
public enum SelectionToolNodeShape
{
    /// <summary>
    /// Represents a rectangular interaction node.
    /// </summary>
    Quad,

    /// <summary>
    /// Represents a circular interaction node.
    /// </summary>
    Circle,

    /// <summary>
    /// Represents a two-headed arrow for horizontal shear along the target's local x axis.
    /// </summary>
    SkewHorizontal,

    /// <summary>
    /// Represents a two-headed arrow for vertical shear along the target's local y axis.
    /// </summary>
    SkewVertical
}
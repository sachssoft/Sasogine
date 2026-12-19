using Sachssoft.Engine.Components.Definitions;
using System.ComponentModel;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Defines the configurable state of a circular arc vector segment.
/// </summary>
public class VectorCircularArcSegmentDefinition : VectorArcSegmentDefinitionBase
{
    /// <summary>
    /// Gets the control node used to define the geometry of the circular arc.
    /// </summary>
    /// <value>
    /// The control node that influences the shape and curvature of the arc.
    /// </value>
    [DefinitionMember(Title = "Control Node", Category = Categories.Design)]
    public VectorNodeDefinition ControlNode
    {
        get;
    } = new();
}
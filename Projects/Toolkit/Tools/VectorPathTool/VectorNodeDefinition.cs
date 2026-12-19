using Sachssoft.Engine.Components.Definitions;
using System.ComponentModel;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Defines the configurable state of a vector node.
/// </summary>
public sealed class VectorNodeDefinition : IDefinition
{
    /// <summary>
    /// Gets or sets the position of the vector node.
    /// </summary>
    /// <value>
    /// The two-dimensional position of the node.
    /// </value>
    [DefinitionMember(Title = "Position", Category = Categories.Transform)]
    public Point2 Position { get; set; }

    /// <summary>
    /// Gets or sets whether the vector node is currently selected.
    /// </summary>
    /// <value>
    /// <see langword="true"/> if the node is selected; otherwise,
    /// <see langword="false"/>.
    /// </value>
    [DefinitionMember(Title = "Selected", Category = Categories.Edit)]
    public bool IsSelected { get; set; }
}
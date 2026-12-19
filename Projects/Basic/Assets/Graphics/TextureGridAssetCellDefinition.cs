using Sachssoft.Engine.Components.Definitions;

namespace Sachssoft.Engine.Assets.Graphics;

/// <summary>
/// Defines a cell within a texture grid asset.
/// </summary>
public class TextureGridAssetCellDefinition
{
    /// <summary>
    /// Gets or sets the column index of the cell.
    /// </summary>
    [DefinitionMember(Title = "Column", Category = Categories.Common)]
    public int Column { get; set; }

    /// <summary>
    /// Gets or sets the row index of the cell.
    /// </summary>
    [DefinitionMember(Title = "Row", Category = Categories.Common)]
    public int Row { get; set; }

    /// <summary>
    /// Gets or sets the resource reference associated with the cell.
    /// </summary>
    /// <remarks>
    /// The reference does not define how the resource is resolved.
    /// It may represent an asset identifier, resource key, path, or
    /// another reference supported by the asset system.
    /// </remarks>
    [DefinitionMember(Title = "Reference", Category = Categories.Common)]
    public string? Reference { get; set; }
}
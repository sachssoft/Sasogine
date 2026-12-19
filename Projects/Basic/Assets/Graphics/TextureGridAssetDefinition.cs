using Sachssoft.Engine.Collections;
using Sachssoft.Engine.Components.Definitions;

namespace Sachssoft.Engine.Assets.Graphics;

/// <summary>
/// Defines a texture grid asset.
/// </summary>
public class TextureGridAssetDefinition : AssetDefinitionBase
{
    /// <summary>
    /// Gets or sets the number of columns in the texture grid.
    /// </summary>
    [DefinitionMember(Title = "Columns", Category = Categories.Common)]
    public int Columns { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of rows in the texture grid.
    /// </summary>
    [DefinitionMember(Title = "Rows", Category = Categories.Common)]
    public int Rows { get; set; } = 1;

    /// <summary>
    /// Gets or sets the cells contained in the texture grid.
    /// </summary>
    [DefinitionMember(Title = "Cells", Category = Categories.Common)]
    public TrackableCollection<TextureGridAssetCellDefinition> Cells { get; } = new();
}
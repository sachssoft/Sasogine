using Sachssoft.Engine.Assets.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Components.Definitions;
using Sachssoft.Engine.Resources;
using System.Collections.Generic;

namespace Sachssoft.Engine.Assets.Data;

/// <summary>
/// Defines an indexed frame set asset.
/// </summary>
/// <remarks>
/// An indexed frame set associates numeric frame indices with enum value names
/// and uses one or more ordered texture assets as the runtime atlas pages.
/// </remarks>
public class IndexedFrameSetDefinition : AssetDefinitionBase
{
    /// <summary>
    /// Gets or sets the document format used to load the frame set data.
    /// </summary>
    [DefinitionMember(Title = "Format Type", Category = Categories.Common)]
    public DocumentFormatType FormatType
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the fallback texture reference used when <see cref="Textures"/> is null or empty.
    /// </summary>
    [DefinitionMember(Title = "Texture", Category = Categories.Common)]
    public Reference<Texture2DAsset>? Texture
    {
        get;
        set;
    }

    /// <summary>Gets or sets ordered atlas page references, taking precedence over <see cref="Texture"/> when nonempty.</summary>
    [DefinitionMember(Title = "Textures", Category = Categories.Common)]
    public IList<Reference<Texture2DAsset>>? Textures
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the mappings between numeric frame indices and enum value names.
    /// </summary>
    [DefinitionMember(Title = "Index Mapping", Category = Categories.Common)]
    public IList<IndexMapping>? IndexMapping
    {
        get;
        set;
    }
}

using Sachssoft.Engine.Assets.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Components.Definitions;
using Sachssoft.Engine.Resources;
using System.Collections.Generic;

namespace Sachssoft.Engine.Assets.Data;

/// <summary>
/// Defines the configuration of a keyed frame set asset.
/// </summary>
/// <remarks>
/// Specifies the document format and texture assets used to build a
/// <see cref="KeyedFrameSet"/> runtime instance.
/// </remarks>
public class KeyedFrameSetAssetDefinition : AssetDefinitionBase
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
}

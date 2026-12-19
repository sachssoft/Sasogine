using Sachssoft.Engine;
using Sachssoft.Engine.Components.Definitions;

namespace Sachssoft.Engine.Assets
{
    /// <summary>
    /// Defines the common contract for asset definitions.
    /// </summary>
    /// <remarks>
    /// Asset definitions describe the configuration used to create
    /// and initialize assets.
    /// </remarks>
    public interface IAssetDefinition : IEngineObjectDefinition
    {
        /// <summary>
        /// Gets or sets the file from which the asset is loaded.
        /// </summary>
        [DefinitionMember(Title = "File", Category = Categories.Common)]
        public IAssetFile? File { get; set; }
    }
}
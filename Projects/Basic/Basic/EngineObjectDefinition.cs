using Sachssoft.Engine.Components.Definitions;
using Sachssoft.Engine.Properties;
using System;

namespace Sachssoft.Engine
{
    /// <summary>
    /// Provides the base definition for engine objects.
    ///
    /// Defines common configuration properties such as the unique identifier
    /// and optional object classification.
    /// </summary>
    public class EngineObjectDefinition : IEngineObjectDefinition, ICustomPropertyProvider
    {
        /// <summary>Optional storage for authored property values.</summary>
        private CustomPropertyCollection? _customProperties;

        /// <summary>
        /// Gets or sets the unique identifier of the engine object.
        ///
        /// A new identifier is generated automatically when the definition is created.
        /// </summary>
        [DefinitionMember(Title = "Id", Category = Categories.Common)]
        public string? Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Gets or sets the optional classification or category of the engine object.
        /// </summary>
        [DefinitionMember(Title = "Class", Category = Categories.Common)]
        public string? Class { get; set; }

        /// <inheritdoc/>
        public bool AreCustomPropertiesEnabled
        {
            get;
            set;
        }

        /// <inheritdoc/>
        public bool IsScriptingEnabled
        {
            get;
            set;
        }

        /// <inheritdoc/>
        public CustomPropertyCollection? CustomProperties => _customProperties;

        /// <inheritdoc/>
        public CustomPropertyCollection GetOrCreateCustomProperties()
        {
            return _customProperties ??= new CustomPropertyCollection();
        }
    }
}
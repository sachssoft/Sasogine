using Sachssoft.Engine;

namespace Sachssoft.Engine.World;

/// <summary>
/// Provides a registry for creating entities from entity definitions.
/// </summary>
/// <remarks>
/// The registry maps <see cref="IEntityDefinition"/> implementations to
/// corresponding <see cref="IEntity"/> implementations for entity creation.
/// </remarks>
[System.Obsolete("The World API is deprecated. Use application-owned world objects and the general engine object and component APIs instead.")]
public sealed class EntityDefinitionRegistry :
    DefinitionObjectRegistry<IEntityDefinition, IEntity>
{
}
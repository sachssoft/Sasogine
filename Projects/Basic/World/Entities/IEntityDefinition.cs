using Sachssoft.Engine;

namespace Sachssoft.Engine.World
{
    /// <summary>
    /// Defines the base contract for entity definitions used by the Sasogine
    /// world system.
    /// </summary>
    /// <remarks>
    /// Entity definitions describe the persistent configuration of entities and
    /// provide the engine object metadata required by
    /// <see cref="IEngineObjectDefinition"/>.
    /// </remarks>
    [System.Obsolete("The World API is deprecated. Use application-owned world objects and the general engine object and component APIs instead.")]
    public interface IEntityDefinition : IEngineObjectDefinition
    {
    }
}
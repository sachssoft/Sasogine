using Sachssoft.Engine;

namespace Sachssoft.Engine.World
{
    /// <summary>
    /// Provides runtime context information used to initialize entities.
    /// </summary>
    /// <remarks>
    /// Implementations can expose runtime services and resources required by
    /// entities during initialization.
    /// </remarks>
    [System.Obsolete("The World API is deprecated. Use application-owned world objects and the general engine object and component APIs instead.")]
    public interface IEntityContext : IEngineObjectContext
    {
    }
}
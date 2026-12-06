using Sachssoft.Engine.Scenes;

namespace Sachssoft.Engine.World
{
    /// <summary>
    /// Defines an entity that participates in the scene update cycle.
    /// </summary>
    /// <remarks>
    /// Entities implementing this interface can perform runtime logic during
    /// each update cycle.
    /// </remarks>
    [System.Obsolete("The World API is deprecated. Use application-owned world objects and the general engine object and component APIs instead.")]
    public interface IUpdatableEntity : IEntity
    {
        /// <summary>
        /// Updates the entity using the specified scene update context.
        /// </summary>
        /// <param name="context">
        /// The context containing information for the current update cycle.
        /// </param>
        void Update(SceneUpdateContext context);
    }
}
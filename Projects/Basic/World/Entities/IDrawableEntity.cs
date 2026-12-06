using Sachssoft.Engine.Scenes;

namespace Sachssoft.Engine.World
{
    /// <summary>
    /// Defines an entity that participates in the scene drawing cycle.
    /// </summary>
    /// <remarks>
    /// Entities implementing this interface can perform rendering operations
    /// during each drawing cycle.
    /// </remarks>
    [System.Obsolete("The World API is deprecated. Use application-owned world objects and the general engine object and component APIs instead.")]
    public interface IDrawableEntity : IEntity
    {
        /// <summary>
        /// Draws the entity using the specified scene draw context.
        /// </summary>
        /// <param name="context">
        /// The context containing information for the current drawing cycle.
        /// </param>
        void Draw(SceneDrawContext context);
    }
}
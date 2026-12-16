using Microsoft.Xna.Framework;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>
/// Defines a texture region with independent rendering behavior.
/// </summary>
public interface ITextureRegion
{
    /// <summary>Draws the texture region using the active frame batch.</summary>
    /// <param name="batch">The active frame batch.</param>
    /// <param name="destination">The destination bounds.</param>
    /// <param name="color">The color tint.</param>
    /// <param name="layerDepth">The sorting depth of the submitted frames.</param>
    void Draw(IFrameBatch batch, Bounds2 destination, Color color, float layerDepth = 0f);
}

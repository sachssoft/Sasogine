using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Defines a common contract for submitting textured frames to an active batch.
/// </summary>
public interface IFrameBatch
{
    /// <summary>Adds a textured frame to the active batch.</summary>
    /// <param name="texture">The source texture; single-texture batches require their bound texture.</param>
    /// <param name="transform">The frame transformation.</param>
    /// <param name="sourceBounds">The source bounds in pixels.</param>
    /// <param name="color">The color tint.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="texture"/> is null.</exception>
    /// <exception cref="System.InvalidOperationException">The batch is inactive or cannot accept the specified texture.</exception>
    /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="layerDepth"/> is not finite.</exception>
    /// <exception cref="System.ObjectDisposedException">The batch has been disposed.</exception>
    void AddFrame(Texture2D texture, QuadTransform transform,
        PixelBounds2 sourceBounds, Color color, float layerDepth = 0f);
}

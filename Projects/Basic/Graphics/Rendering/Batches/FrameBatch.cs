using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>
/// Renders textured frames from a texture atlas.
/// </summary>
public sealed class FrameBatch : QuadBatchBase, IFrameBatch
{
    /// <summary>
    /// Creates a new frame batch.
    /// </summary>
    /// <param name="graphicsDevice">Graphics device used for rendering.</param>
    /// <param name="initialCapacity">Initial number of frames the batch can hold.</param>
    public FrameBatch(
        GraphicsDevice graphicsDevice,
        int initialCapacity = 1024)
        : base(
            graphicsDevice,
            initialCapacity)
    {
    }

    /// <summary>
    /// Adds a frame at a world position.
    /// </summary>
    /// <param name="position">
    /// World position of the frame.
    /// </param>
    /// <param name="sourceBounds">
    /// Pixel bounds inside the texture atlas.
    /// </param>
    /// <param name="color">
    /// Color tint.
    /// </param>
    public void AddFrame(
        Point2 position,
        PixelBounds2 sourceBounds,
        Color color)
    {
        AddFrame(position, sourceBounds, color, 0f);
    }

    /// <summary>
    /// Adds a frame at a world position with the specified sorting depth.
    /// </summary>
    /// <param name="position">World position of the frame.</param>
    /// <param name="sourceBounds">Pixel bounds inside the texture atlas.</param>
    /// <param name="color">Color tint.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(Point2 position, PixelBounds2 sourceBounds, Color color, float layerDepth = 0f)
    {
        QuadTransform transform =
            new()
            {
                Position = position,
                Scale = Vector2.One,
                Rotation = 0f,
                Origin = Vector2.Zero
            };

        AddFrame(
            transform,
            sourceBounds,
            color,
            layerDepth);
    }

    /// <summary>
    /// Adds a transformed frame.
    /// </summary>
    /// <param name="transform">
    /// Transformation applied to the frame.
    /// </param>
    /// <param name="sourceBounds">
    /// Pixel bounds inside the texture atlas.
    /// </param>
    /// <param name="color">
    /// Color tint.
    /// </param>
    public void AddFrame(
        QuadTransform transform,
        PixelBounds2 sourceBounds,
        Color color)
    {
        AddFrame(transform, sourceBounds, color, 0f);
    }

    /// <summary>
    /// Adds a transformed frame with the specified sorting depth.
    /// </summary>
    /// <param name="transform">Transformation applied to the frame.</param>
    /// <param name="sourceBounds">Pixel bounds inside the texture atlas.</param>
    /// <param name="color">Color tint.</param>
    /// <param name="layerDepth">Finite sorting depth; larger values are farther back.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
    public void AddFrame(QuadTransform transform, PixelBounds2 sourceBounds, Color color, float layerDepth = 0f)
    {
        Matrix matrix = transform.ToMatrix();

        AddQuad(
            matrix,
            sourceBounds,
            color,
            layerDepth);
    }

    /// <inheritdoc/>
    void IFrameBatch.AddFrame(Texture2D texture, QuadTransform transform,
        PixelBounds2 sourceBounds, Color color, float layerDepth)
    {
        ArgumentNullException.ThrowIfNull(texture);

        if (!ReferenceEquals(texture, BoundTexture))
            throw new InvalidOperationException("The texture does not match the bound texture.");

        AddFrame(transform, sourceBounds, color, layerDepth);
    }

    /// <summary>
    /// Creates a centered frame transformation.
    /// </summary>
    /// <param name="position">
    /// World position of the frame center.
    /// </param>
    /// <param name="sourceBounds">
    /// Pixel bounds inside the texture atlas.
    /// </param>
    /// <returns>
    /// Transformation with the origin set to the frame center.
    /// </returns>
    public static QuadTransform CreateCenteredTransform(
        Point2 position,
        PixelBounds2 sourceBounds)
    {
        return new QuadTransform
        {
            Position = position,
            Scale = Vector2.One,
            Rotation = 0f,
            Origin = new Vector2(
                sourceBounds.Width / 2f,
                sourceBounds.Height / 2f)
        };
    }
}
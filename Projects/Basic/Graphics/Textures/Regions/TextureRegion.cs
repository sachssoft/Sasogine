using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Resources;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a rectangular texture region that fills its destination.</summary>
/// <remarks>The region references the source texture without owning or disposing it.</remarks>
public sealed class TextureRegion : ITextureRegion, ISourceRegion
{
    /// <summary>Initializes a rectangular texture region.</summary>
    /// <param name="texture">The source texture.</param>
    /// <param name="sourceBounds">The source bounds in pixels.</param>
    public TextureRegion(Texture2D texture, PixelBounds2 sourceBounds)
    {
        ValidateSource(texture, sourceBounds);
        Texture = texture;
        SourceBounds = sourceBounds;
    }

    /// <summary>Gets the source texture.</summary>
    public Texture2D Texture
    {
        get;
    }

    /// <inheritdoc/>
    public PixelBounds2 SourceBounds
    {
        get;
    }

    /// <inheritdoc/>
    public void Draw(IFrameBatch batch, Bounds2 destination, Color color, float layerDepth = 0f)
    {
        DrawFrame(batch, Texture, SourceBounds, destination, color, layerDepth);
    }

    /// <summary>Validates a source rectangle against its texture.</summary>
    /// <param name="texture">The source texture.</param>
    /// <param name="source">The source rectangle in pixels.</param>
    internal static void ValidateSource(Texture2D texture, PixelBounds2 source)
    {
        ArgumentNullException.ThrowIfNull(texture);

        if (source.Left < 0 || source.Top < 0 ||
            source.Right <= source.Left || source.Bottom <= source.Top ||
            source.Right > texture.Width || source.Bottom > texture.Height)
            throw new ArgumentOutOfRangeException(nameof(source));
    }

    /// <summary>Determines whether the destination has finite, positive dimensions.</summary>
    /// <param name="destination">The destination bounds.</param>
    /// <returns>Whether the bounds can be drawn.</returns>
    internal static bool IsDrawable(Bounds2 destination)
    {
        return float.IsFinite(destination.X) && float.IsFinite(destination.Y) &&
            float.IsFinite(destination.Width) && float.IsFinite(destination.Height) &&
            destination.Width > 0f && destination.Height > 0f;
    }

    /// <summary>Submits one rectangular textured frame.</summary>
    /// <param name="batch">The active frame batch.</param>
    /// <param name="texture">The source texture.</param>
    /// <param name="source">The source rectangle in pixels.</param>
    /// <param name="destination">The destination rectangle.</param>
    /// <param name="color">The color tint.</param>
    /// <param name="layerDepth">The sorting depth.</param>
    internal static void DrawFrame(IFrameBatch batch, Texture2D texture,
        PixelBounds2 source, Bounds2 destination, Color color, float layerDepth)
    {
        ArgumentNullException.ThrowIfNull(batch);

        if (!IsDrawable(destination) || source.Width <= 0 || source.Height <= 0)
            return;

        QuadTransform transform = new(destination.Location,
            new Vector2(destination.Width, destination.Height));
        batch.AddFrame(texture, transform, source, color, layerDepth);
    }

    /// <summary>Validates the repetition mode.</summary>
    /// <param name="mode">The requested repetition mode.</param>
    internal static void ValidateRepeatMode(RepeatMode mode)
    {
        if (mode is not (RepeatMode.None or RepeatMode.RepeatX or RepeatMode.RepeatY or RepeatMode.RepeatXY))
            throw new ArgumentOutOfRangeException(nameof(mode));
    }

    /// <summary>Submits a rectangular section with optional repetition and outside-anchored cropping.</summary>
    /// <param name="batch">The active frame batch.</param>
    /// <param name="texture">The source texture.</param>
    /// <param name="source">The original source rectangle.</param>
    /// <param name="destination">The destination rectangle.</param>
    /// <param name="repeatX">Whether to repeat along the horizontal axis.</param>
    /// <param name="repeatY">Whether to repeat along the vertical axis.</param>
    /// <param name="fixedX">Whether the horizontal source extent is fixed.</param>
    /// <param name="fixedY">Whether the vertical source extent is fixed.</param>
    /// <param name="anchorRight">Whether horizontal cropping retains the right edge.</param>
    /// <param name="anchorBottom">Whether vertical cropping retains the bottom edge.</param>
    /// <param name="color">The color tint.</param>
    /// <param name="layerDepth">The sorting depth.</param>
    internal static void DrawSection(IFrameBatch batch, Texture2D texture,
        PixelBounds2 source, Bounds2 destination, bool repeatX, bool repeatY,
        bool fixedX, bool fixedY, bool anchorRight, bool anchorBottom, Color color, float layerDepth)
    {
        if (!IsDrawable(destination) || source.Width <= 0 || source.Height <= 0)
            return;

        int width = fixedX ? CropLength(destination.Width, source.Width) : source.Width;
        int height = fixedY ? CropLength(destination.Height, source.Height) : source.Height;
        int sourceX = anchorRight ? source.Right - width : source.X;
        int sourceY = anchorBottom ? source.Bottom - height : source.Y;
        double stepX = repeatX ? width : destination.Width;
        double stepY = repeatY ? height : destination.Height;
        double countX = Math.Ceiling(destination.Width / stepX);
        double countY = Math.Ceiling(destination.Height / stepY);

        if (countX * countY > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(destination), "The destination requires too many frames.");

        for (int y = 0; y < (int)countY; y++)
        {
            double offsetY = y * stepY;
            float tileHeight = (float)Math.Min(stepY, destination.Height - offsetY);
            int cropHeight = repeatY ? CropLength(tileHeight, height) : height;

            for (int x = 0; x < (int)countX; x++)
            {
                double offsetX = x * stepX;
                float tileWidth = (float)Math.Min(stepX, destination.Width - offsetX);
                int cropWidth = repeatX ? CropLength(tileWidth, width) : width;
                PixelBounds2 tile = new(sourceX, sourceY, cropWidth, cropHeight);
                Bounds2 target = new((float)(destination.X + offsetX), (float)(destination.Y + offsetY),
                    tileWidth, tileHeight);
                DrawFrame(batch, texture, tile, target, color, layerDepth);
            }
        }
    }

    /// <summary>Computes fixed outer extents and shares the available space when they do not fit.</summary>
    /// <param name="length">The available destination length.</param>
    /// <param name="start">The natural leading extent.</param>
    /// <param name="end">The natural trailing extent.</param>
    /// <returns>The leading and trailing destination extents.</returns>
    internal static (float Start, float End) FitEdges(float length, int start, int end)
    {
        double total = (double)start + end;

        if (total <= length)
            return (start, end);

        float first = (float)(length * (start / total));
        return (first, length - first);
    }

    /// <summary>Rounds a partial source extent up to a whole pixel without exceeding the source.</summary>
    /// <param name="length">The desired extent.</param>
    /// <param name="maximum">The maximum available source extent.</param>
    /// <returns>The cropped pixel extent.</returns>
    private static int CropLength(float length, int maximum)
    {
        return (int)Math.Clamp(Math.Ceiling(length), 1d, maximum);
    }
}

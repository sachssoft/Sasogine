using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Resources;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a texture region with configurable scaling behavior.</summary>
/// <remarks>The region references but does not own its texture. Cropping uses whole source pixels.</remarks>
public sealed class StretchTextureRegion : ITextureRegion, ISourceRegion
{
    /// <summary>Initializes a stretchable texture region.</summary>
    /// <param name="texture">The source texture.</param>
    /// <param name="sourceBounds">The source rectangle in pixels.</param>
    /// <param name="stretchMode">The initial scaling behavior.</param>
    public StretchTextureRegion(Texture2D texture, PixelBounds2 sourceBounds,
        StretchMode stretchMode = StretchMode.Fill)
    {
        TextureRegion.ValidateSource(texture, sourceBounds);
        Texture = texture;
        SourceBounds = sourceBounds;
        StretchMode = stretchMode;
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

    /// <summary>Gets or sets the scaling behavior.</summary>
    public StretchMode StretchMode
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public void Draw(IFrameBatch batch, Bounds2 destination, Color color, float layerDepth = 0f)
    {
        ArgumentNullException.ThrowIfNull(batch);

        if (!TextureRegion.IsDrawable(destination))
            return;

        PixelBounds2 source = SourceBounds;
        double scaleX = destination.Width / (double)source.Width;
        double scaleY = destination.Height / (double)source.Height;

        switch (StretchMode)
        {
            case StretchMode.Fill:
                break;

            case StretchMode.None:
            {
                float width = Math.Min(source.Width, destination.Width);
                float height = Math.Min(source.Height, destination.Height);
                source = CropCentered(source, width, height);
                destination = Center(destination, width, height);
                break;
            }

            case StretchMode.Uniform:
            {
                double scale = Math.Min(scaleX, scaleY);
                destination = Center(destination, (float)(source.Width * scale), (float)(source.Height * scale));
                break;
            }

            case StretchMode.UniformToFill:
            {
                double scale = Math.Max(scaleX, scaleY);
                source = CropCentered(source, destination.Width / scale, destination.Height / scale);
                break;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(StretchMode));
        }

        TextureRegion.DrawFrame(batch, Texture, source, destination, color, layerDepth);
    }

    /// <summary>Centers a rectangle within the specified destination.</summary>
    /// <param name="bounds">The available destination.</param>
    /// <param name="width">The rectangle width.</param>
    /// <param name="height">The rectangle height.</param>
    /// <returns>The centered bounds.</returns>
    private static Bounds2 Center(Bounds2 bounds, float width, float height)
    {
        return new Bounds2(bounds.X + (bounds.Width - width) * 0.5f,
            bounds.Y + (bounds.Height - height) * 0.5f, width, height);
    }

    /// <summary>Crops a source rectangle around its center using whole pixels.</summary>
    /// <param name="source">The original source rectangle.</param>
    /// <param name="width">The desired source width.</param>
    /// <param name="height">The desired source height.</param>
    /// <returns>The centered source crop.</returns>
    private static PixelBounds2 CropCentered(PixelBounds2 source, double width, double height)
    {
        int w = (int)Math.Clamp(Math.Ceiling(width), 1d, source.Width);
        int h = (int)Math.Clamp(Math.Ceiling(height), 1d, source.Height);
        return new PixelBounds2(source.X + (source.Width - w) / 2,
            source.Y + (source.Height - h) / 2, w, h);
    }
}

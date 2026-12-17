using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Resources;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a nine-patch region cut from a single source rectangle.</summary>
/// <remarks>Fixed border extents retain their natural size and are cropped at their inner edges
/// when the destination is smaller. The source texture is not owned.</remarks>
public sealed class SingleNinePatchTextureRegion : ITextureRegion, ISourceRegion
{
    /// <summary>Initializes a nine-patch region from a single texture.</summary>
    /// <param name="texture">The source texture.</param>
    /// <param name="sourceBounds">The source rectangle in pixels.</param>
    /// <param name="insets">The fixed border extents in source pixels.</param>
    /// <param name="repeatMode">The initial repetition mode for flexible axes.</param>
    /// <param name="destinationInsets">Optional rendered border extents in logical units.</param>
    public SingleNinePatchTextureRegion(Texture2D texture, PixelBounds2 sourceBounds,
        PixelInsets2 insets, RepeatMode repeatMode = RepeatMode.None, PixelInsets2? destinationInsets = null)
    {
        TextureRegion.ValidateSource(texture, sourceBounds);
        TextureRegion.ValidateRepeatMode(repeatMode);

        if (insets.Left < 0 || insets.Top < 0 || insets.Right < 0 || insets.Bottom < 0 ||
            (long)insets.Left + insets.Right >= sourceBounds.Width ||
            (long)insets.Top + insets.Bottom >= sourceBounds.Height)
            throw new ArgumentOutOfRangeException(nameof(insets));

        if (destinationInsets is { } d && (d.Left < 0 || d.Top < 0 || d.Right < 0 || d.Bottom < 0))
            throw new ArgumentOutOfRangeException(nameof(destinationInsets));

        DestinationInsets = destinationInsets;
        Texture = texture;
        SourceBounds = sourceBounds;
        Insets = insets;
        RepeatMode = repeatMode;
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

    /// <summary>Gets the fixed border extents in source pixels.</summary>
    public PixelInsets2 Insets
    {
        get;
    }

    /// <summary>Gets the optional rendered border extents, independent of source slicing.</summary>
    public PixelInsets2? DestinationInsets { get; }

    /// <summary>Gets or sets repetition along flexible patch axes.</summary>
    public RepeatMode RepeatMode
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public void Draw(IFrameBatch batch, Bounds2 destination, Color color, float layerDepth = 0f)
    {
        ArgumentNullException.ThrowIfNull(batch);
        TextureRegion.ValidateRepeatMode(RepeatMode);

        if (!TextureRegion.IsDrawable(destination))
            return;

        PixelBounds2 source = SourceBounds;
        Span<int> sourceX = stackalloc int[4] { source.Left, source.Left + Insets.Left, source.Right - Insets.Right, source.Right };
        Span<int> sourceY = stackalloc int[4] { source.Top, source.Top + Insets.Top, source.Bottom - Insets.Bottom, source.Bottom };
        PixelInsets2 edges = DestinationInsets ?? Insets;
        var (left, right) = TextureRegion.FitEdges(destination.Width, edges.Left, edges.Right);
        var (top, bottom) = TextureRegion.FitEdges(destination.Height, edges.Top, edges.Bottom);
        Span<float> targetX = stackalloc float[4] { 0f, left, destination.Width - right, destination.Width };
        Span<float> targetY = stackalloc float[4] { 0f, top, destination.Height - bottom, destination.Height };
        bool repeatX = RepeatMode is RepeatMode.RepeatX or RepeatMode.RepeatXY;
        bool repeatY = RepeatMode is RepeatMode.RepeatY or RepeatMode.RepeatXY;

        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                PixelBounds2 part = new(sourceX[x], sourceY[y],
                    sourceX[x + 1] - sourceX[x], sourceY[y + 1] - sourceY[y]);
                Bounds2 target = new(destination.X + targetX[x], destination.Y + targetY[y],
                    targetX[x + 1] - targetX[x], targetY[y + 1] - targetY[y]);
                TextureRegion.DrawSection(batch, Texture, part, target,
                    x == 1 && repeatX, y == 1 && repeatY, x != 1 && !DestinationInsets.HasValue, y != 1 && !DestinationInsets.HasValue,
                    x == 2, y == 2, color, layerDepth);
            }
        }
    }
}

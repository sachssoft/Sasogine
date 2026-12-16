using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Resources;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a three-patch region cut from a single source rectangle.</summary>
/// <remarks>End sections retain their extent along the primary axis and are cropped when necessary.
/// The perpendicular axis stretches to fill the destination. The source texture is not owned.</remarks>
public sealed class SingleThreePatchTextureRegion : ITextureRegion, ISourceRegion
{
    /// <summary>Initializes a three-patch region from a single texture.</summary>
    /// <param name="texture">The source texture.</param>
    /// <param name="sourceBounds">The source rectangle in pixels.</param>
    /// <param name="orientation">The primary patch axis.</param>
    /// <param name="start">The fixed leading extent in pixels.</param>
    /// <param name="end">The fixed trailing extent in pixels.</param>
    /// <param name="repeatMode">The initial center repetition mode.</param>
    public SingleThreePatchTextureRegion(Texture2D texture, PixelBounds2 sourceBounds,
        Orientation orientation, int start, int end, RepeatMode repeatMode = RepeatMode.None)
    {
        TextureRegion.ValidateSource(texture, sourceBounds);
        TextureRegion.ValidateRepeatMode(repeatMode);

        if (orientation is not (Orientation.Horizontal or Orientation.Vertical))
            throw new ArgumentOutOfRangeException(nameof(orientation));

        int length = orientation == Orientation.Horizontal ? sourceBounds.Width : sourceBounds.Height;

        if (start < 0 || start >= length)
            throw new ArgumentOutOfRangeException(nameof(start));

        if (end < 0 || end >= length - start)
            throw new ArgumentOutOfRangeException(nameof(end));

        Texture = texture;
        SourceBounds = sourceBounds;
        Orientation = orientation;
        Start = start;
        End = end;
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

    /// <summary>Gets the primary patch axis.</summary>
    public Orientation Orientation
    {
        get;
    }

    /// <summary>Gets the fixed leading extent in source pixels.</summary>
    public int Start
    {
        get;
    }

    /// <summary>Gets the fixed trailing extent in source pixels.</summary>
    public int End
    {
        get;
    }

    /// <summary>Gets or sets repetition along the primary axis.</summary>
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

        bool horizontal = Orientation == Orientation.Horizontal;
        PixelBounds2 source = SourceBounds;
        int length = horizontal ? source.Width : source.Height;
        float targetLength = horizontal ? destination.Width : destination.Height;
        var (start, end) = TextureRegion.FitEdges(targetLength, Start, End);
        Span<int> sourceEdges = stackalloc int[4] { 0, Start, length - End, length };
        Span<float> targetEdges = stackalloc float[4] { 0f, start, targetLength - end, targetLength };

        for (int i = 0; i < 3; i++)
        {
            int offset = sourceEdges[i];
            int extent = sourceEdges[i + 1] - offset;
            float targetOffset = targetEdges[i];
            float targetExtent = targetEdges[i + 1] - targetOffset;
            PixelBounds2 part = horizontal
                ? new(source.X + offset, source.Y, extent, source.Height)
                : new(source.X, source.Y + offset, source.Width, extent);
            Bounds2 target = horizontal
                ? new(destination.X + targetOffset, destination.Y, targetExtent, destination.Height)
                : new(destination.X, destination.Y + targetOffset, destination.Width, targetExtent);
            TextureRegion.DrawSection(batch, Texture, part, target,
                i == 1 && horizontal && (RepeatMode is RepeatMode.RepeatX or RepeatMode.RepeatXY),
                i == 1 && !horizontal && (RepeatMode is RepeatMode.RepeatY or RepeatMode.RepeatXY),
                i != 1 && horizontal, i != 1 && !horizontal,
                i == 2 && horizontal, i == 2 && !horizontal, color, layerDepth);
        }
    }
}

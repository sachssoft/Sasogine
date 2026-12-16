using System;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a three-patch region assembled from independent texture regions.</summary>
/// <remarks>Missing sections are omitted. Use a multi-texture batch if the sections reference different textures.
/// End extents are derived from source pixels along the primary axis.</remarks>
public sealed class MultiThreePatchTextureRegion : ITextureRegion
{
    /// <summary>Initializes a three-patch region from independent sections.</summary>
    /// <param name="start">The optional leading section.</param>
    /// <param name="center">The optional center section.</param>
    /// <param name="end">The optional trailing section.</param>
    /// <param name="orientation">The primary patch axis.</param>
    /// <param name="repeatMode">The initial center repetition mode.</param>
    public MultiThreePatchTextureRegion(TextureRegion? start, TextureRegion? center,
        TextureRegion? end, Orientation orientation, RepeatMode repeatMode = RepeatMode.None)
    {
        TextureRegion.ValidateRepeatMode(repeatMode);

        if (orientation is not (Orientation.Horizontal or Orientation.Vertical))
            throw new ArgumentOutOfRangeException(nameof(orientation));

        Start = start;
        Center = center;
        End = end;
        Orientation = orientation;
        RepeatMode = repeatMode;
    }

    /// <summary>Gets the optional leading section.</summary>
    public TextureRegion? Start
    {
        get;
    }

    /// <summary>Gets the optional center section.</summary>
    public TextureRegion? Center
    {
        get;
    }

    /// <summary>Gets the optional trailing section.</summary>
    public TextureRegion? End
    {
        get;
    }

    /// <summary>Gets the primary patch axis.</summary>
    public Orientation Orientation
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
        float length = horizontal ? destination.Width : destination.Height;
        int startLength = horizontal ? Start?.SourceBounds.Width ?? 0 : Start?.SourceBounds.Height ?? 0;
        int endLength = horizontal ? End?.SourceBounds.Width ?? 0 : End?.SourceBounds.Height ?? 0;
        var (start, end) = TextureRegion.FitEdges(length, startLength, endLength);
        Span<float> edges = stackalloc float[4] { 0f, start, length - end, length };

        for (int i = 0; i < 3; i++)
        {
            TextureRegion? part = i == 0 ? Start : i == 1 ? Center : End;

            if (part is null)
                continue;

            float offset = edges[i];
            float extent = edges[i + 1] - offset;
            Bounds2 target = horizontal
                ? new(destination.X + offset, destination.Y, extent, destination.Height)
                : new(destination.X, destination.Y + offset, destination.Width, extent);
            TextureRegion.DrawSection(batch, part.Texture, part.SourceBounds, target,
                i == 1 && horizontal && (RepeatMode is RepeatMode.RepeatX or RepeatMode.RepeatXY),
                i == 1 && !horizontal && (RepeatMode is RepeatMode.RepeatY or RepeatMode.RepeatXY),
                i != 1 && horizontal, i != 1 && !horizontal,
                i == 2 && horizontal, i == 2 && !horizontal, color, layerDepth);
        }
    }
}

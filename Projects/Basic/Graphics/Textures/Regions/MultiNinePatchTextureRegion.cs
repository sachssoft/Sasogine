using System;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a nine-patch region assembled from independent texture regions.</summary>
/// <remarks>Missing sections are omitted. Nonempty sections in each fixed border column or row
/// must share the corresponding source extent. Different textures require a multi-texture batch.</remarks>
public sealed class MultiNinePatchTextureRegion : ITextureRegion
{
    /// <summary>Initializes a nine-patch region from independent sections.</summary>
    /// <param name="topLeft">The optional top-left corner section.</param>
    /// <param name="top">The optional top edge section.</param>
    /// <param name="topRight">The optional top-right corner section.</param>
    /// <param name="left">The optional left edge section.</param>
    /// <param name="center">The optional center section.</param>
    /// <param name="right">The optional right edge section.</param>
    /// <param name="bottomLeft">The optional bottom-left corner section.</param>
    /// <param name="bottom">The optional bottom edge section.</param>
    /// <param name="bottomRight">The optional bottom-right corner section.</param>
    /// <param name="repeatMode">The initial repetition mode for flexible axes.</param>
    public MultiNinePatchTextureRegion(TextureRegion? topLeft, TextureRegion? top, TextureRegion? topRight,
        TextureRegion? left, TextureRegion? center, TextureRegion? right,
        TextureRegion? bottomLeft, TextureRegion? bottom, TextureRegion? bottomRight,
        RepeatMode repeatMode = RepeatMode.None)
    {
        TextureRegion.ValidateRepeatMode(repeatMode);
        Insets = new PixelInsets2(
            GetExtent(topLeft, left, bottomLeft, true),
            GetExtent(topLeft, top, topRight, false),
            GetExtent(topRight, right, bottomRight, true),
            GetExtent(bottomLeft, bottom, bottomRight, false));
        TopLeft = topLeft;
        Top = top;
        TopRight = topRight;
        Left = left;
        Center = center;
        Right = right;
        BottomLeft = bottomLeft;
        Bottom = bottom;
        BottomRight = bottomRight;
        RepeatMode = repeatMode;
    }

    /// <summary>Gets the optional top-left corner section.</summary>
    public TextureRegion? TopLeft
    {
        get;
    }

    /// <summary>Gets the optional top edge section.</summary>
    public TextureRegion? Top
    {
        get;
    }

    /// <summary>Gets the optional top-right corner section.</summary>
    public TextureRegion? TopRight
    {
        get;
    }

    /// <summary>Gets the optional left edge section.</summary>
    public TextureRegion? Left
    {
        get;
    }

    /// <summary>Gets the optional center section.</summary>
    public TextureRegion? Center
    {
        get;
    }

    /// <summary>Gets the optional right edge section.</summary>
    public TextureRegion? Right
    {
        get;
    }

    /// <summary>Gets the optional bottom-left corner section.</summary>
    public TextureRegion? BottomLeft
    {
        get;
    }

    /// <summary>Gets the optional bottom edge section.</summary>
    public TextureRegion? Bottom
    {
        get;
    }

    /// <summary>Gets the optional bottom-right corner section.</summary>
    public TextureRegion? BottomRight
    {
        get;
    }

    /// <summary>Gets the fixed border extents derived from the assigned sections.</summary>
    public PixelInsets2 Insets
    {
        get;
    }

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

        var (left, right) = TextureRegion.FitEdges(destination.Width, Insets.Left, Insets.Right);
        var (top, bottom) = TextureRegion.FitEdges(destination.Height, Insets.Top, Insets.Bottom);
        Span<float> targetX = stackalloc float[4] { 0f, left, destination.Width - right, destination.Width };
        Span<float> targetY = stackalloc float[4] { 0f, top, destination.Height - bottom, destination.Height };
        bool repeatX = RepeatMode is RepeatMode.RepeatX or RepeatMode.RepeatXY;
        bool repeatY = RepeatMode is RepeatMode.RepeatY or RepeatMode.RepeatXY;

        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                TextureRegion? part = (y * 3 + x) switch
                {
                    0 => TopLeft,
                    1 => Top,
                    2 => TopRight,
                    3 => Left,
                    4 => Center,
                    5 => Right,
                    6 => BottomLeft,
                    7 => Bottom,
                    8 => BottomRight,
                    _ => null
                };

                if (part is null)
                    continue;

                Bounds2 target = new(destination.X + targetX[x], destination.Y + targetY[y],
                    targetX[x + 1] - targetX[x], targetY[y + 1] - targetY[y]);
                TextureRegion.DrawSection(batch, part.Texture, part.SourceBounds, target,
                    x == 1 && repeatX, y == 1 && repeatY, x != 1, y != 1,
                    x == 2, y == 2, color, layerDepth);
            }
        }
    }

    /// <summary>Determines and validates the common source extent of a fixed border.</summary>
    /// <param name="first">The first optional section.</param>
    /// <param name="second">The second optional section.</param>
    /// <param name="third">The third optional section.</param>
    /// <param name="horizontal">Whether to compare widths rather than heights.</param>
    /// <returns>The common extent, or zero when all sections are missing.</returns>
    private static int GetExtent(TextureRegion? first, TextureRegion? second, TextureRegion? third, bool horizontal)
    {
        int a = horizontal ? first?.SourceBounds.Width ?? 0 : first?.SourceBounds.Height ?? 0;
        int b = horizontal ? second?.SourceBounds.Width ?? 0 : second?.SourceBounds.Height ?? 0;
        int c = horizontal ? third?.SourceBounds.Width ?? 0 : third?.SourceBounds.Height ?? 0;
        int extent = Math.Max(a, Math.Max(b, c));

        if ((a != 0 && a != extent) || (b != 0 && b != extent) || (c != 0 && c != extent))
            throw new ArgumentException("Sections in the same fixed border must have matching source extents.");

        return extent;
    }
}

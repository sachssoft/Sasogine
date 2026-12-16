using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Resources;

namespace Sachssoft.Engine.Graphics.Textures;

/// <summary>Represents a texture region repeated along selected destination axes.</summary>
/// <remarks>Unrepeated axes stretch to fill the destination. The source texture is not owned.</remarks>
public sealed class TileTextureRegion : ITextureRegion, ISourceRegion
{
    /// <summary>Initializes a tiled texture region.</summary>
    /// <param name="texture">The source texture.</param>
    /// <param name="sourceBounds">The source rectangle in pixels.</param>
    /// <param name="repeatMode">The initial repetition mode.</param>
    public TileTextureRegion(Texture2D texture, PixelBounds2 sourceBounds,
        RepeatMode repeatMode = RepeatMode.RepeatXY)
    {
        TextureRegion.ValidateSource(texture, sourceBounds);
        TextureRegion.ValidateRepeatMode(repeatMode);
        Texture = texture;
        SourceBounds = sourceBounds;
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

    /// <summary>Gets or sets the repetition mode.</summary>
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
        TextureRegion.DrawSection(batch, Texture, SourceBounds, destination,
            RepeatMode is RepeatMode.RepeatX or RepeatMode.RepeatXY,
            RepeatMode is RepeatMode.RepeatY or RepeatMode.RepeatXY,
            false, false, false, false, color, layerDepth);
    }
}

using System;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Textures;

namespace Sachssoft.Engine.Controls.Brushes;

/// <summary>
/// Fills a rectangular control area with a texture region.
/// </summary>
/// <remarks>The brush borrows the region and its source textures. It neither owns nor disposes graphics resources.</remarks>
public sealed class TextureBrush : Brush
{
    /// <summary>
    /// Stores the alpha representation of the region's source textures.
    /// </summary>
    private TextureAlphaMode _alphaMode = TextureAlphaMode.Premultiplied;

    /// <summary>Stores the premultiplied texture tint.</summary>
    private Color _tint = Color.White;

    /// <summary>Identifies changes to the texture alpha mode.</summary>
    private static readonly PropertyChangedEventArgs AlphaModeChangedArgs = new(nameof(AlphaMode));

    /// <summary>Identifies changes to the texture tint.</summary>
    private static readonly PropertyChangedEventArgs TintChangedArgs = new(nameof(Tint));

    /// <summary>
    /// Initializes a brush that fills its destination with the entire texture.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    public TextureBrush(Texture2D texture)
        : this(texture, GetFullBounds(texture))
    {
    }

    /// <summary>
    /// Initializes a brush that fills its destination with a texture crop.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="sourceBounds">The source rectangle in pixels.</param>
    public TextureBrush(Texture2D texture, PixelBounds2 sourceBounds)
        : this(new TextureRegion(texture, sourceBounds))
    {
    }

    /// <summary>
    /// Initializes a brush that scales the entire texture using the specified stretch mode.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="stretchMode">The scaling behavior.</param>
    public TextureBrush(Texture2D texture, StretchMode stretchMode)
        : this(texture, GetFullBounds(texture), stretchMode)
    {
    }

    /// <summary>
    /// Initializes a brush that scales a texture crop using the specified stretch mode.
    /// </summary>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="sourceBounds">The source rectangle in pixels.</param>
    /// <param name="stretchMode">The scaling behavior.</param>
    public TextureBrush(Texture2D texture, PixelBounds2 sourceBounds, StretchMode stretchMode)
        : this(new StretchTextureRegion(texture, sourceBounds, stretchMode))
    {
    }

    /// <summary>
    /// Initializes a brush that uses the supplied region's drawing behavior.
    /// </summary>
    /// <param name="region">The borrowed texture region.</param>
    /// <exception cref="ArgumentNullException">The region is null.</exception>
    public TextureBrush(ITextureRegion region)
    {
        ArgumentNullException.ThrowIfNull(region);
        Region = region;
    }

    /// <summary>
    /// Gets or sets the alpha representation shared by the region's source textures.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The alpha mode is not defined.</exception>
    public TextureAlphaMode AlphaMode
    {
        get => _alphaMode;
        set
        {
            ControlAlpha.Validate(value);
            SetNotify(ref _alphaMode, value, AlphaModeChangedArgs);
        }
    }

    /// <summary>
    /// Gets the borrowed region that determines how the texture is drawn.
    /// </summary>
    public ITextureRegion Region
    {
        get;
    }

    /// <summary>
    /// Gets or sets the premultiplied tint before brush and control opacity are applied.
    /// </summary>
    public Color Tint
    {
        get => _tint;
        set => SetNotify(ref _tint, value, TintChangedArgs);
    }

    /// <inheritdoc/>
    public override void Draw(ControlDrawContext context, Bounds2 destination)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (Opacity == 0f || Tint.A == 0)
            return;

        context.DrawTextureRegion(Region, destination, Tint * Opacity, AlphaMode);
    }

    /// <summary>
    /// Gets the entire pixel bounds of the supplied texture.
    /// </summary>
    /// <param name="texture">The source texture.</param>
    /// <returns>The rectangle covering the entire texture.</returns>
    /// <exception cref="ArgumentNullException">The texture is null.</exception>
    private static PixelBounds2 GetFullBounds(Texture2D texture)
    {
        ArgumentNullException.ThrowIfNull(texture);
        return new PixelBounds2(0, 0, texture.Width, texture.Height);
    }
}

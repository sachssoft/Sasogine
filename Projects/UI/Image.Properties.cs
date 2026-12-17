using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Textures;
using Sachssoft.Engine.Resources;
using System;

namespace Sachssoft.Engine.Controls;

public partial class Image
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "Image";

    /// <summary>
    /// Gets or sets a borrowed texture.
    /// </summary>
    public Texture2D? Source
    {
        get => ConfigSource;
        set => ConfigSource = value;
    }

    /// <summary>
    /// Gets or sets a named region resolved by the UI texture region registry.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public string Region
    {
        get => ConfigRegion;
        set => ConfigRegion = value;
    }

    /// <summary>
    /// Gets or sets image scaling for raw textures and legacy atlas image definitions.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public StretchMode Stretch
    {
        get => ConfigStretch;
        set => ConfigStretch = value;
    }

    /// <summary>
    /// Gets or sets premultiplied tint.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color Tint
    {
        get => ConfigTint;
        set => ConfigTint = value;
    }

    /// <summary>
    /// Gets or sets the source texture's alpha representation. The default is premultiplied.
    /// </summary>
    /// <remarks>The source remains caller-owned and is never converted or copied.</remarks>
    [StyleProperty(Category = "Appearance")]
    public TextureAlphaMode AlphaMode
    {
        get => _styleAlphaMode.Value;
        set
        {
            ControlAlpha.Validate(value);

            if (_styleAlphaMode.SetLocal(value))
                NotifyPropertyChanged(AlphaModeChangedArgs);
        }
    }

    /// <summary>Gets or sets the region stored in the style property.</summary>
    internal string ConfigRegion
    {
        get => _styleRegion.Value;
        set
        {
            if (_styleRegion.SetLocal(value))
                NotifyPropertyChanged(RegionChangedArgs);
        }
    }

    /// <summary>Gets or sets the stretch stored in the style property.</summary>
    internal StretchMode ConfigStretch
    {
        get => _styleStretch.Value;
        set
        {
            if (_styleStretch.SetLocal(value))
                NotifyPropertyChanged(StretchChangedArgs);
        }
    }

    /// <summary>Gets or sets the tint stored in the style property.</summary>
    internal Color ConfigTint
    {
        get => _styleTint.Value;
        set
        {
            if (_styleTint.SetLocal(value))
                NotifyPropertyChanged(TintChangedArgs);
        }
    }

    /// <summary>Gets or replaces the caller-owned texture reference.</summary>
    internal Texture2D? ConfigSource
    {
        get => _storedSource;
        set => SetNotify(ref _storedSource, value, SourceStorageArgs);
    }

    /// <summary>Gets or sets the optional source crop for an explicitly assigned texture.</summary>
    internal Rectangle? ConfigSourceRectangle
    {
        get => _storedSourceRectangle;
        set => SetNotify(ref _storedSourceRectangle, value, SourceRectangleStorageArgs);
    }

    /// <summary>
    /// Gets or sets an optional crop within the caller-owned source texture; null displays the whole texture.
    /// </summary>
    public Rectangle? SourceRectangle
    {
        get => ConfigSourceRectangle;
        set => ConfigSourceRectangle = value;
    }
}

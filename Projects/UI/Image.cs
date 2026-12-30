using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Textures;
using Sachssoft.Engine.Resources;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A texture or atlas image suitable for arbitrary control content.
/// </summary>
public partial class Image : Control
{
    /// <summary>Reuses the notification arguments for changes to the alpha representation.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs AlphaModeChangedArgs = new(nameof(AlphaMode));

    /// <summary>Reuses the atlas region notification arguments.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs RegionChangedArgs = new(nameof(Region));

    /// <summary>Reuses the source rectangle notification arguments.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SourceRectangleStorageArgs = new(nameof(SourceRectangle));

    /// <summary>Reuses the source texture notification arguments.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SourceStorageArgs = new(nameof(Source));

    /// <summary>Reuses the image scaling notification arguments.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StretchChangedArgs = new(nameof(Stretch));

    /// <summary>Reuses the tint notification arguments.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TintChangedArgs = new(nameof(Tint));

    /// <summary>Stores the optional explicit texture crop.</summary>
    private Rectangle? _storedSourceRectangle;

    private static readonly System.ComponentModel.PropertyChangedEventArgs OutlineColorChangedArgs = new(nameof(OutlineColor));
    private static readonly System.ComponentModel.PropertyChangedEventArgs OutlineThicknessChangedArgs = new(nameof(OutlineThickness));

    private StyleProperty<Color> _styleOutlineColor = new(Color.Transparent);
    private StyleProperty<float> _styleOutlineThickness = new(0f);

    /// <summary>Stores the effective premultiplied tint.</summary>
    private StyleProperty<Color> _styleTint = new(Color.White);

    /// <summary>Stores the effective scaling mode.</summary>
    private StyleProperty<StretchMode> _styleStretch = new(StretchMode.Uniform);

    /// <summary>Stores the effective texture alpha mode and its style fallback.</summary>
    private StyleProperty<TextureAlphaMode> _styleAlphaMode = new(TextureAlphaMode.Premultiplied);

    /// <summary>Stores the effective skin region name.</summary>
    private StyleProperty<string> _styleRegion = new(string.Empty);

    /// <summary>References the caller-owned image texture.</summary>
    private Texture2D? _storedSource;

    /// <summary>
    /// Creates an image.
    /// </summary>
    public Image() : base()
    {
    }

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

    /// <summary>
    /// Gets or sets the premultiplied modulation color of the image outline.
    /// The default is transparent, which disables outline rendering.
    /// </summary>
    /// <remarks>
    /// Black produces a source-independent silhouette.
    /// Other colors are multiplied by the source texture colors.
    /// </remarks>
    [StyleProperty(Category = "Appearance")]
    public Color OutlineColor
    {
        get => _styleOutlineColor.Value;
        set
        {
            if (_styleOutlineColor.SetLocal(value))
                NotifyPropertyChanged(OutlineColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the outline thickness in logical UI units.
    /// Zero disables outline rendering.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The value is negative or not finite.
    /// </exception>
    [StyleProperty(Category = "Appearance", Min = 0)]
    public float OutlineThickness
    {
        get => _styleOutlineThickness.Value;
        set
        {
            ValidateOutlineThickness(value);
            if (_styleOutlineThickness.SetLocal(value))
                NotifyPropertyChanged(OutlineThicknessChangedArgs);
        }
    }

    private static void ValidateOutlineThickness(float value)
    {
        if (!float.IsFinite(value) || value < 0f)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Gets or sets the region stored in the style property.</summary>
    internal string ConfigRegion
    {
        get => _styleRegion.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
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
            ValidateStretch(value);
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
    /// The crop is ignored when no source texture is assigned.
    /// </summary>
    public Rectangle? SourceRectangle
    {
        get => ConfigSourceRectangle;
        set => ConfigSourceRectangle = value;
    }

    /// <summary>Rejects scaling modes unsupported by image rendering.</summary>
    /// <param name="value">The requested scaling mode.</param>
    private static void ValidateStretch(StretchMode value)
    {
        if (value is not (StretchMode.None or StretchMode.Fill or StretchMode.Uniform or StretchMode.UniformToFill))
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Resolves the explicitly assigned raw texture and its validated crop.</summary>
    /// <returns>The raw texture and source rectangle.</returns>
    private (Texture2D? Texture, Rectangle Source) Resolve()
    {
        Texture2D? texture = Source;
        if (texture is null)
            return (null, Rectangle.Empty);
        Rectangle rectangle = ConfigSourceRectangle ?? texture.Bounds;
        if (rectangle.X < 0 || rectangle.Y < 0 || rectangle.Width < 0 || rectangle.Height < 0 ||
            (long)rectangle.X + rectangle.Width > texture.Width || (long)rectangle.Y + rectangle.Height > texture.Height)
            throw new InvalidOperationException("Image crop lies outside its texture.");
        return (texture, rectangle);
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (Source is null && Region.Length > 0)
        {
            ITextureRegion? region = ResolveNamedRegion(out SkinRegion? definition);
            return region is not null ? GetNaturalSize(region) : definition?.NaturalSize ?? new Size2(0, 0);
        }

        Rectangle source = Resolve().Source;

        if (Stretch == StretchMode.UniformToFill &&
            float.IsFinite(available.Width) && float.IsFinite(available.Height))
            return new Size2(available.Width, available.Height);

        return new Size2(source.Width, source.Height);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        Bounds2 b = new(Padding.Left, Padding.Top, ContentBounds.Width, ContentBounds.Height);

        if (Source is null && Region.Length > 0)
        {
            ITextureRegion? region = ResolveNamedRegion(out SkinRegion? definition);

            if (region is null)
                return;

            if (definition is not null && definition.Mode is ("Fixed" or "Stretch" or "Tile" or "NineSlice" or "NineSliceRepeat"))
            {
                Texture2D? texture = region switch
                {
                    TextureRegion plain => plain.Texture,
                    StretchTextureRegion stretch => stretch.Texture,
                    TileTextureRegion tile => tile.Texture,
                    SingleNinePatchTextureRegion nine => nine.Texture,
                    _ => null
                };

                if (texture is not null)
                {
                    DrawImage(context, texture, definition.Source, b);
                    return;
                }
            }

            if (OutlineColor.A > 0 && OutlineThickness > 0f && region is TextureRegion plainRegion)
            {
                DrawImage(context, plainRegion.Texture, (Rectangle)plainRegion.SourceBounds, b);
                return;
            }

            using (context.PushClipScope(b))
                context.DrawTextureRegion(region, b, Tint, AlphaMode);

            return;
        }

        var source = Resolve();

        if (source.Texture is not null)
            DrawImage(context, source.Texture, source.Source, b);
    }

    /// <summary>Draws a raw texture crop with the Image control's scaling and clipping rules.</summary>
    /// <param name="context">The active UI drawing context.</param>
    /// <param name="texture">The borrowed source texture.</param>
    /// <param name="source">The source rectangle in pixels.</param>
    /// <param name="b">The available content bounds.</param>
    private void DrawImage(ControlDrawContext context, Texture2D texture, Rectangle source, Bounds2 b)
    {
        if (source.Width <= 0 || source.Height <= 0 || b.Width <= 0 || b.Height <= 0)
            return;

        Bounds2 clip = b;
        float outline = OutlineColor.A > 0 ? OutlineThickness : 0f;

        if (outline > 0f)
        {
            outline = MathF.Min(outline, MathF.Min(b.Width, b.Height) / 2f);
            b = new Bounds2(b.X + outline, b.Y + outline,
                b.Width - outline * 2f, b.Height - outline * 2f);

            if (b.Width <= 0f || b.Height <= 0f)
                return;
        }

        float w = source.Width, h = source.Height;
        if (Stretch == StretchMode.Fill)
        {
            w = b.Width;
            h = b.Height;
        }
        else if (Stretch is StretchMode.Uniform or StretchMode.UniformToFill)
        {
            float x = b.Width / w, y = b.Height / h, scale = Stretch == StretchMode.Uniform ? MathF.Min(x, y) : MathF.Max(x, y);
            w *= scale;
            h *= scale;
        }
        else if (Stretch != StretchMode.None)
            throw new InvalidOperationException("Invalid image stretch mode.");
        Bounds2 destination = new(b.X + (b.Width - w) / 2, b.Y + (b.Height - h) / 2, w, h);

        using (context.PushClipScope(clip))
        {
            if (outline > 0f)
                context.DrawTextureOutline(texture, source, destination, OutlineColor, outline, AlphaMode);

            context.DrawTexture(texture, source, destination, Tint, AlphaMode);
        }
    }

    /// <summary>Resolves an image region while distinguishing legacy skin entries from runtime overrides.</summary>
    /// <param name="definition">Metadata for the matched skin entry, or null for a programmatic override.</param>
    /// <returns>The resolved runtime region, or null when no textures are attached or no entry exists.</returns>
    private ITextureRegion? ResolveNamedRegion(out SkinRegion? definition)
    {
        definition = null;
        UIRegistry? registry = Workspace?.Registry;

        if (registry is null)
            return null;

        ControlSkin? skin = registry.Skin;

        if (!registry.TextureRegions.TryGet(Region, out ITextureRegion? region))
        {
            if (skin is not null && skin.Texture is null)
                definition = skin.FindMetadata(Region);

            return null;
        }

        definition = skin?.FindMetadata(Region, region);

        return region;
    }

    /// <summary>Determines the natural size of a built-in region without drawing it.</summary>
    /// <param name="region">The resolved texture region.</param>
    /// <returns>The source-derived size, or zero for a custom region without source dimensions.</returns>
    private static Size2 GetNaturalSize(ITextureRegion region)
    {
        if (region is ISourceRegion source)
            return new Size2(source.SourceBounds.Width, source.SourceBounds.Height);

        if (region is MultiThreePatchTextureRegion three)
        {
            Size2 a = GetPartSize(three.Start);
            Size2 b = GetPartSize(three.Center);
            Size2 c = GetPartSize(three.End);
            return three.Orientation == Orientation.Horizontal
                ? new Size2(a.Width + b.Width + c.Width, Math.Max(a.Height, Math.Max(b.Height, c.Height)))
                : new Size2(Math.Max(a.Width, Math.Max(b.Width, c.Width)), a.Height + b.Height + c.Height);
        }

        if (region is MultiNinePatchTextureRegion nine)
        {
            float width = Math.Max(GetPartSize(nine.Top).Width, Math.Max(GetPartSize(nine.Center).Width, GetPartSize(nine.Bottom).Width));
            float height = Math.Max(GetPartSize(nine.Left).Height, Math.Max(GetPartSize(nine.Center).Height, GetPartSize(nine.Right).Height));
            return new Size2((float)nine.Insets.Left + nine.Insets.Right + width, (float)nine.Insets.Top + nine.Insets.Bottom + height);
        }

        return new Size2(0, 0);
    }

    /// <summary>Gets the natural size of an optional rectangular patch.</summary>
    /// <param name="part">The optional patch.</param>
    /// <returns>The source dimensions, or zero for an omitted patch.</returns>
    private static Size2 GetPartSize(TextureRegion? part)
        => part is null ? new Size2(0, 0) : new Size2(part.SourceBounds.Width, part.SourceBounds.Height);

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The explicit style values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(AlphaMode):
                    TextureAlphaMode alphaMode = Converters.Convert<TextureAlphaMode>(nameof(TextureAlphaMode), entry.Value);
                    ControlAlpha.Validate(alphaMode);
                    if (_styleAlphaMode.Apply(alphaMode))
                        NotifyPropertyChanged(AlphaModeChangedArgs);
                    break;
                case nameof(Region):
                    if (_styleRegion.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(RegionChangedArgs);
                    break;
                case nameof(Stretch):
                    StretchMode stretch = Converters.Convert<StretchMode>(nameof(StretchMode), entry.Value);
                    ValidateStretch(stretch);
                    if (_styleStretch.Apply(stretch))
                        NotifyPropertyChanged(StretchChangedArgs);
                    break;
                case nameof(OutlineColor):
                    if (_styleOutlineColor.Apply(Converters.Convert<Color>("Color", entry.Value)))
                        NotifyPropertyChanged(OutlineColorChangedArgs);
                    break;
                case nameof(OutlineThickness):
                    float thickness = Converters.Convert<float>("Single", entry.Value);
                    ValidateOutlineThickness(thickness);
                    if (_styleOutlineThickness.Apply(thickness))
                        NotifyPropertyChanged(OutlineThicknessChangedArgs);
                    break;
                case nameof(Tint):
                    if (_styleTint.Apply(Converters.Convert<Color>("Color", entry.Value)))
                        NotifyPropertyChanged(TintChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(AlphaMode):
                return _styleAlphaMode.HasLocalValue;
            case nameof(Region):
                return _styleRegion.HasLocalValue;
            case nameof(Stretch):
                return _styleStretch.HasLocalValue;
            case nameof(OutlineColor):
                return _styleOutlineColor.HasLocalValue;
            case nameof(OutlineThickness):
                return _styleOutlineThickness.HasLocalValue;
            case nameof(Tint):
                return _styleTint.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The name of the style property whose local assignment is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(AlphaMode):
                if (_styleAlphaMode.ClearLocal())
                    NotifyPropertyChanged(AlphaModeChangedArgs);
                return;
            case nameof(Region):
                if (_styleRegion.ClearLocal())
                    NotifyPropertyChanged(RegionChangedArgs);
                return;
            case nameof(Stretch):
                if (_styleStretch.ClearLocal())
                    NotifyPropertyChanged(StretchChangedArgs);
                return;
            case nameof(OutlineColor):
                if (_styleOutlineColor.ClearLocal())
                    NotifyPropertyChanged(OutlineColorChangedArgs);
                return;
            case nameof(OutlineThickness):
                if (_styleOutlineThickness.ClearLocal())
                    NotifyPropertyChanged(OutlineThicknessChangedArgs);
                return;
            case nameof(Tint):
                if (_styleTint.ClearLocal())
                    NotifyPropertyChanged(TintChangedArgs);
                return;
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();

        if (_styleAlphaMode.BeginStyle(TextureAlphaMode.Premultiplied))
            NotifyPropertyChanged(AlphaModeChangedArgs);
        if (_styleRegion.BeginStyle(string.Empty))
            NotifyPropertyChanged(RegionChangedArgs);
        if (_styleStretch.BeginStyle(StretchMode.Uniform))
            NotifyPropertyChanged(StretchChangedArgs);
        if (_styleOutlineColor.BeginStyle(Color.Transparent))
            NotifyPropertyChanged(OutlineColorChangedArgs);
        if (_styleOutlineThickness.BeginStyle(0f))
            NotifyPropertyChanged(OutlineThicknessChangedArgs);
        if (_styleTint.BeginStyle(Color.White))
            NotifyPropertyChanged(TintChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleAlphaMode.CommitStyle())
            NotifyPropertyChanged(AlphaModeChangedArgs);
        if (_styleRegion.CommitStyle())
            NotifyPropertyChanged(RegionChangedArgs);
        if (_styleStretch.CommitStyle())
            NotifyPropertyChanged(StretchChangedArgs);
        if (_styleOutlineColor.CommitStyle())
            NotifyPropertyChanged(OutlineColorChangedArgs);
        if (_styleOutlineThickness.CommitStyle())
            NotifyPropertyChanged(OutlineThicknessChangedArgs);
        if (_styleTint.CommitStyle())
            NotifyPropertyChanged(TintChangedArgs);
    }
}

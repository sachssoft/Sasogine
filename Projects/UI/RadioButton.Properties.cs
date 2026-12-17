namespace Sachssoft.Engine.Controls;

public partial class RadioButton
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(RadioButton);

    /// <summary>
    /// Gets whether layout reserves space for the selection glyph.
    /// </summary>
    protected virtual bool HasGlyph => true;

    /// <summary>Gets or locally assigns the size of the selection glyph.</summary>
    internal Size2 ConfigGlyphSize
    {
        get => _styleGlyphSize.Value;
        set
        {
            if (_styleGlyphSize.SetLocal(value))
                NotifyPropertyChanged(GlyphSizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets GlyphSize; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Size2 GlyphSize
    {
        get => ConfigGlyphSize;
        set => ConfigGlyphSize = value;
    }

    /// <summary>Gets or locally assigns the spacing between the glyph and content.</summary>
    internal float ConfigTextSpacing
    {
        get => _styleTextSpacing.Value;
        set
        {
            if (_styleTextSpacing.SetLocal(value))
                NotifyPropertyChanged(TextSpacingChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets TextSpacing; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public float TextSpacing
    {
        get => ConfigTextSpacing;
        set => ConfigTextSpacing = value;
    }
}

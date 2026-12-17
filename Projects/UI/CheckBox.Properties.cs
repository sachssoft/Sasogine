namespace Sachssoft.Engine.Controls;

public partial class CheckBox
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "CheckBox";

    /// <summary>
    /// Gets or sets the checked state; null represents the mixed state.
    /// </summary>
    public new bool? IsChecked
    {
        get => ConfigIsChecked;
        set => SetChecked(value);
    }

    /// <summary>
    /// Gets or sets whether activation cycles through checked, mixed and unchecked states.
    /// </summary>
    public bool IsThreeState
    {
        get => ConfigIsThreeState;
        set => ConfigIsThreeState = value;
    }

    /// <summary>
    /// Gets whether layout reserves space for the selection glyph.
    /// </summary>
    protected virtual bool HasGlyph => true;

    /// <summary>Gets or locally assigns whether activation supports the mixed state.</summary>
    internal bool ConfigIsThreeState
    {
        get => _styleIsThreeState.Value;
        set
        {
            if (_styleIsThreeState.SetLocal(value))
                NotifyPropertyChanged(IsThreeStateChangedArgs);
        }
    }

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
    public float TextSpacing
    {
        get => ConfigTextSpacing;
        set => ConfigTextSpacing = value;
    }
}

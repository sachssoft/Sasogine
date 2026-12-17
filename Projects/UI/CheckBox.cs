namespace Sachssoft.Engine.Controls;

/// <summary>
/// A toggle button rendered with a checkbox glyph and an optional indeterminate state.
/// </summary>
public partial class CheckBox : ToggleButton
{
    /// <summary>Identifies changes to GlyphSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs GlyphSizeChangedArgs = new(nameof(GlyphSize));

    /// <summary>Identifies changes to TextSpacing.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextSpacingChangedArgs = new(nameof(TextSpacing));

    /// <summary>Stores the styled or locally assigned selection glyph size.</summary>
    private StyleProperty<Size2> _styleGlyphSize = new(new Size2(24));

    /// <summary>Stores the styled or locally assigned gap between the selection glyph and content.</summary>
    private StyleProperty<float> _styleTextSpacing = new(8f);

    /// <summary>
    /// Initializes a new check box instance.
    /// </summary>
    public CheckBox() : base()
    {
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available) => HasGlyph
        ? MeasureSelectionGlyph(context, available, GlyphSize, TextSpacing)
        : base.MeasureOverride(context, available);

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        if (HasGlyph)
            ArrangeSelectionGlyph(bounds, GlyphSize, TextSpacing);
        else
            base.ArrangeOverride(bounds);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context) => DrawSelectionGlyph(context, GlyphSize);

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);

        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(GlyphSize):
                    if (_styleGlyphSize.Apply(Converters.Convert<Size2>("Size2", entry.Value)))
                        NotifyPropertyChanged(GlyphSizeChangedArgs);
                    break;

                case nameof(TextSpacing):
                    if (_styleTextSpacing.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(TextSpacingChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(GlyphSize):
                if (_styleGlyphSize.ClearLocal())
                    NotifyPropertyChanged(GlyphSizeChangedArgs);
                return;

            case nameof(TextSpacing):
                if (_styleTextSpacing.ClearLocal())
                    NotifyPropertyChanged(TextSpacingChangedArgs);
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

        if (_styleGlyphSize.BeginStyle(new Size2(24)))
            NotifyPropertyChanged(GlyphSizeChangedArgs);

        if (_styleTextSpacing.BeginStyle(8f))
            NotifyPropertyChanged(TextSpacingChangedArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleGlyphSize.CommitStyle())
            NotifyPropertyChanged(GlyphSizeChangedArgs);

        if (_styleTextSpacing.CommitStyle())
            NotifyPropertyChanged(TextSpacingChangedArgs);
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(GlyphSize):
                return _styleGlyphSize.HasLocalValue;
            case nameof(TextSpacing):
                return _styleTextSpacing.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }
}

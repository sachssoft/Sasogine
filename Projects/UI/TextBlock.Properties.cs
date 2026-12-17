using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls;

public partial class TextBlock
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "TextBlock";

    /// <summary>Gets the measured text, including cached automatic line breaks.</summary>
    protected string DisplayText => _displayText;

    /// <summary>Gets the arranged text origin in local logical coordinates.</summary>
    protected Vector2 TextPosition => _textPosition;

    /// <summary>
    /// Gets or sets the text to measure and display; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string Text
    {
        get => ConfigText;
        set => ConfigText = value;
    }

    /// <summary>
    /// Gets or sets text alignment along the horizontal content axis.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TextHorizontalAlignment
    {
        get => ConfigTextHorizontalAlignment;
        set => ConfigTextHorizontalAlignment = value;
    }

    /// <summary>
    /// Gets or sets text alignment along the vertical content axis.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TextVerticalAlignment
    {
        get => ConfigTextVerticalAlignment;
        set => ConfigTextVerticalAlignment = value;
    }

    /// <summary>
    /// Gets or sets whether text automatically wraps to fit the available width; defaults to false.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public bool WrapText
    {
        get => ConfigWrapText;
        set => ConfigWrapText = value;
    }

    /// <summary>Gets or sets the text stored in the style property.</summary>
    internal string ConfigText
    {
        get => _styleText.Value;
        set
        {
            if (_styleText.SetLocal(value))
                NotifyPropertyChanged(TextChangedArgs);
        }
    }

    /// <summary>Gets or sets the text horizontal alignment stored in the style property.</summary>
    internal LayoutAlignment ConfigTextHorizontalAlignment
    {
        get => _styleTextHorizontalAlignment.Value;
        set
        {
            if (_styleTextHorizontalAlignment.SetLocal(value))
                NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
        }
    }

    /// <summary>Gets or sets the text vertical alignment stored in the style property.</summary>
    internal LayoutAlignment ConfigTextVerticalAlignment
    {
        get => _styleTextVerticalAlignment.Value;
        set
        {
            if (_styleTextVerticalAlignment.SetLocal(value))
                NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        }
    }

    /// <summary>Gets or sets the wrap text stored in the style property.</summary>
    internal bool ConfigWrapText
    {
        get => _styleWrapText.Value;
        set
        {
            if (_styleWrapText.SetLocal(value))
                NotifyPropertyChanged(WrapTextChangedArgs);
        }
    }
}

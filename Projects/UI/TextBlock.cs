using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Displays text with cached measurement, wrapping, and placement.
/// </summary>
public partial class TextBlock : Control
{
    /// <summary>Identifies changes to Text.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextChangedArgs = new(nameof(Text));

    /// <summary>Identifies changes to TextHorizontalAlignment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextHorizontalAlignmentChangedArgs = new(nameof(TextHorizontalAlignment));

    /// <summary>Identifies changes to TextVerticalAlignment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextVerticalAlignmentChangedArgs = new(nameof(TextVerticalAlignment));

    /// <summary>Identifies changes to WrapText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs WrapTextChangedArgs = new(nameof(WrapText));

    /// <summary>Stores the font associated with the cached text measurement.</summary>
    private IFont? _measuredFont;

    /// <summary>Stores the measured size of the cached display text.</summary>
    private Size2 _textSize;

    /// <summary>Stores the styled or locally assigned text horizontal alignment.</summary>
    private StyleProperty<LayoutAlignment> _styleTextHorizontalAlignment = new(LayoutAlignment.Start);

    /// <summary>Stores the styled or locally assigned text vertical alignment.</summary>
    private StyleProperty<LayoutAlignment> _styleTextVerticalAlignment = new(LayoutAlignment.Center);

    /// <summary>Stores the styled or locally assigned wrap text.</summary>
    private StyleProperty<bool> _styleAutoFitWidth = new(false);
    private float _textScaleX = 1f;

    private StyleProperty<bool> _styleWrapText = new(false);

    /// <summary>Stores the styled or locally assigned text.</summary>
    private StyleProperty<string> _styleText = new(string.Empty);

    /// <summary>Stores the arranged text origin in control-local coordinates.</summary>
    private Vector2 _textPosition;

    /// <summary>Stores whether wrapping was enabled for the cached measurement.</summary>
    private bool _measuredWrap;

    /// <summary>Indicates that the cached text metrics are valid.</summary>
    private bool _metricsValid;

    /// <summary>Indicates that the cached metrics must be refreshed during preparation.</summary>
    private bool _pendingTextMetrics;

    /// <summary>Stores the available width used by the cached wrapping operation.</summary>
    private float _wrapWidth;

    /// <summary>Stores the text resulting from the most recent measurement, including automatic wrapping.</summary>
    private string _displayText = string.Empty;

    /// <summary>Stores the text used by the latest measurement.</summary>
    private string? _measuredText;

    /// <summary>
    /// Initializes a text display with default style settings.
    /// </summary>
    public TextBlock() : base()
    {
    }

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

    /// <summary>Gets or sets whether unwrapped text is compressed horizontally to fit the arranged content width.</summary>
    [StyleProperty(Category = "Layout")]
    public bool AutoFitWidth
    {
        get => _styleAutoFitWidth.Value;
        set
        {
            if (_styleAutoFitWidth.SetLocal(value))
                NotifyPropertyChanged(AutoFitWidthChangedArgs);
        }
    }

    private static readonly System.ComponentModel.PropertyChangedEventArgs AutoFitWidthChangedArgs = new(nameof(AutoFitWidth));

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

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs notification)
    {
        // Exact built-in types keep custom subclass measurement contracts unchanged.
        if (notification.PropertyName == nameof(Text) && Text is not null && _metricsValid && !AutoFitWidth && !WrapText && !_measuredWrap &&
            Workspace is { LocalLayoutRoot: null } && (GetType() == typeof(TextBlock) || GetType() == typeof(Label)))
        {
            _pendingTextMetrics = true;
            InvalidateVisual();
            InvalidatePreparation();
            return;
        }

        base.OnPropertyChanged(notification);
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        if (!_pendingTextMetrics)
            return;
        _pendingTextMetrics = false;
        if (!_metricsValid || WrapText || _measuredFont is null)
        {
            InvalidateMeasure();
            return;
        }

        try
        {
            Size2 size = _measuredFont.Measure(Text);
            ValidateSize(size, false);
            bool unchanged = size.Width == _textSize.Width && size.Height == _textSize.Height;
            _displayText = _measuredText = Text;
            _textSize = size;
            if (!unchanged)
                InvalidateMeasure();
        }
        catch
        {
            InvalidateMeasure();
            throw;
        }
    }

    /// <inheritdoc/>
    protected override void OnFontChanged()
    {
        _metricsValid = false;
        base.OnFontChanged();
    }

    /// <summary>
    /// Invalidates layout and cached text metrics after an external font resource changes.
    /// </summary>
    public override void InvalidateLayout()
    {
        _metricsValid = false;
        base.InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        ArgumentNullException.ThrowIfNull(Text);
        if (!IsAlignment(TextHorizontalAlignment) || !IsAlignment(TextVerticalAlignment))
            throw new InvalidOperationException("Invalid text alignment.");
        var font = GetFont(context);
        if (!_metricsValid || !ReferenceEquals(_measuredFont, font) || _measuredText != Text || _measuredWrap != WrapText || WrapText && _wrapWidth != available.Width)
        {
            _metricsValid = false;
            string display = WrapText ? ControlTextLayout.Wrap(font, Text, available.Width) : Text;
            Size2 size = font.Measure(display);
            ValidateSize(size, false);
            _displayText = display;
            _textSize = size;
            _measuredText = Text;
            _measuredFont = font;
            _measuredWrap = WrapText;
            _wrapWidth = available.Width;
            _metricsValid = true;
        }

        return AutoFitWidth && !WrapText ? new Size2(MathF.Min(_textSize.Width, available.Width), _textSize.Height) : _textSize;
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        DrawText(context);
    }

    /// <summary>
    /// Draws the current label text inside the padding using matching metrics.
    /// </summary>
    /// <param name="context">The current drawing context.</param>
    protected virtual void DrawText(ControlDrawContext context)
    {
        DrawText(context, IsAvailable() ? Foreground : DisabledForeground);
    }

    /// <summary>Draws the cached text layout using a derived control's state brush.</summary>
    /// <param name="context">The current drawing context.</param>
    /// <param name="color">The resolved text brush.</param>
    protected void DrawText(ControlDrawContext context, Brush color) =>
        context.DrawText(_measuredFont!, _displayText, _textPosition, color, _textScaleX);

    /// <summary>
    /// Caches the local text position when layout assigns new content bounds.
    /// </summary>
    /// <param name="contentBounds">The arranged content bounds in workspace coordinates.</param>
    protected override void ArrangeOverride(Bounds2 contentBounds)
    {
        if (!IsAlignment(TextHorizontalAlignment) || !IsAlignment(TextVerticalAlignment))
            throw new InvalidOperationException("Invalid text alignment.");
        base.ArrangeOverride(contentBounds);
        _textScaleX = AutoFitWidth && !WrapText && _textSize.Width > 0 ? Math.Clamp(contentBounds.Width / _textSize.Width, 0f, 1f) : 1f;
        Bounds2 ink = AutoFitWidth && !WrapText && _measuredFont is { HasInkBounds: true }
            ? _measuredFont.MeasureInkBounds(_displayText)
            : new Bounds2(0, 0, _textSize.Width, _textSize.Height);
        if (ink.Width <= 0 || ink.Height <= 0)
            ink = new Bounds2(0, 0, _textSize.Width, _textSize.Height);

        if (AutoFitWidth && !WrapText && ink.Width > 0)
            _textScaleX = Math.Clamp(contentBounds.Width / MathF.Max(ink.Width, _textSize.Width), 0f, 1f);

        _textPosition = new Vector2(
            Padding.Left + Offset(contentBounds.Width - ink.Width * _textScaleX, TextHorizontalAlignment) - ink.X * _textScaleX,
            Padding.Top + Offset(contentBounds.Height - ink.Height, TextVerticalAlignment) - ink.Y);
    }

    /// <summary>Calculates a text alignment offset within the available spare space.</summary>
    /// <param name="spare">The space remaining after measuring the text.</param>
    /// <param name="alignment">The requested text alignment.</param>
    /// <returns>The offset along the relevant content axis.</returns>
    private static float Offset(float spare, LayoutAlignment alignment) => alignment switch
    {
        LayoutAlignment.Center => spare / 2,
        LayoutAlignment.End => spare,
        _ => 0
    };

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
                case nameof(Text):
                    if (_styleText.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(TextChangedArgs);
                    break;
                case nameof(TextHorizontalAlignment):
                    if (_styleTextHorizontalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
                    break;
                case nameof(TextVerticalAlignment):
                    if (_styleTextVerticalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
                    break;
                case nameof(AutoFitWidth):
                    if (_styleAutoFitWidth.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(AutoFitWidthChangedArgs);
                    break;
                case nameof(WrapText):
                    if (_styleWrapText.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(WrapTextChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(Text):
                return _styleText.HasLocalValue;
            case nameof(TextHorizontalAlignment):
                return _styleTextHorizontalAlignment.HasLocalValue;
            case nameof(TextVerticalAlignment):
                return _styleTextVerticalAlignment.HasLocalValue;
            case nameof(AutoFitWidth):
                return _styleAutoFitWidth.HasLocalValue;
            case nameof(WrapText):
                return _styleWrapText.HasLocalValue;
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
            case nameof(Text):
                if (_styleText.ClearLocal())
                    NotifyPropertyChanged(TextChangedArgs);
                return;
            case nameof(TextHorizontalAlignment):
                if (_styleTextHorizontalAlignment.ClearLocal())
                    NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
                return;
            case nameof(TextVerticalAlignment):
                if (_styleTextVerticalAlignment.ClearLocal())
                    NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
                return;
            case nameof(AutoFitWidth):
                if (_styleAutoFitWidth.ClearLocal())
                    NotifyPropertyChanged(AutoFitWidthChangedArgs);
                return;
            case nameof(WrapText):
                if (_styleWrapText.ClearLocal())
                    NotifyPropertyChanged(WrapTextChangedArgs);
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
        if (_styleText.BeginStyle(string.Empty))
            NotifyPropertyChanged(TextChangedArgs);
        if (_styleTextHorizontalAlignment.BeginStyle(LayoutAlignment.Start))
            NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
        if (_styleTextVerticalAlignment.BeginStyle(LayoutAlignment.Center))
            NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        if (_styleAutoFitWidth.BeginStyle(false))
            NotifyPropertyChanged(AutoFitWidthChangedArgs);
        if (_styleWrapText.BeginStyle(false))
            NotifyPropertyChanged(WrapTextChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleText.CommitStyle())
            NotifyPropertyChanged(TextChangedArgs);
        if (_styleTextHorizontalAlignment.CommitStyle())
            NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
        if (_styleTextVerticalAlignment.CommitStyle())
            NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        if (_styleAutoFitWidth.CommitStyle())
            NotifyPropertyChanged(AutoFitWidthChangedArgs);
        if (_styleWrapText.CommitStyle())
            NotifyPropertyChanged(WrapTextChangedArgs);
    }
}

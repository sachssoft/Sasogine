using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A numeric range bar that distinguishes a click to edit from a captured drag.
/// </summary>
public partial class ValueBar : RangeControl
{
    /// <summary>Identifies changes to <see cref="CultureName"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CultureNameArgs = new(nameof(CultureName));

    /// <summary>Identifies changes to DragThreshold.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DragThresholdArgs = new(nameof(DragThreshold));

    /// <summary>Identifies changes to IsDragging.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DraggingArgs = new(nameof(IsDragging));

    /// <summary>Identifies changes to <see cref="NumberFormat"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NumberFormatArgs = new(nameof(NumberFormat));

    /// <summary>Identifies changes to ThumbWidth.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ThumbWidthArgs = new(nameof(ThumbWidth));

    /// <summary>Stores the pointer captured by the active gesture.</summary>
    private ControlPointer _pointer;

    /// <summary>Stores the measured size of the cached display text.</summary>
    private Size2 _textSize;

    /// <summary>Stores the styled or locally assigned pointer movement threshold.</summary>
    private StyleProperty<float> _DragThreshold = new(4);

    /// <summary>Stores the styled or locally assigned horizontal thumb width.</summary>
    private StyleProperty<float> _ThumbWidth = new(18);

    /// <summary>Stores the style value and local override for <see cref="CultureName"/>.</summary>
    private StyleProperty<string> _styleCultureName = new(string.Empty);

    /// <summary>Stores the style value and local override for <see cref="NumberFormat"/>.</summary>
    private StyleProperty<string> _styleNumberFormat = new("0.###");

    /// <summary>Stores the initial workspace position of the active pointer gesture.</summary>
    private Vector2 _pressPosition;

    /// <summary>Stores the arranged text origin in control-local coordinates.</summary>
    private Vector2 _textPosition;

    /// <summary>Indicates that a pointer gesture is active and may become a drag.</summary>
    private bool _armed;

    /// <summary>Stores whether the active pointer gesture has exceeded the drag threshold.</summary>
    private bool _isDragging;

    /// <summary>Stores the value used to generate the cached numeric text.</summary>
    private float _displayValue = float.NaN;

    /// <summary>Stores the range value at the beginning of the pointer gesture.</summary>
    private float _pressValue;

    /// <summary>Stores the formatted numeric display text.</summary>
    private string _text = string.Empty;

    /// <summary>Stores the culture used by the cached label.</summary>
    private string? _displayCulture;

    /// <summary>Stores the format used by the cached label.</summary>
    private string? _displayFormat;

    /// <summary>
    /// Occurs after a click without dragging, or an Enter/F2 keyboard activation.
    /// </summary>
    public event EventHandler? EditRequested;

    /// <summary>
    /// Gets whether the current pointer gesture exceeded the drag threshold.
    /// </summary>
    public bool IsDragging
    {
        get => _isDragging;
        private set => SetNotify(ref _isDragging, value, DraggingArgs);
    }

    /// <summary>
    /// Gets or sets the standard or custom numeric display format. Formatting does not change the stored value.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string NumberFormat
    {
        get => _styleNumberFormat.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != NumberFormat)
                _ = 0f.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            if (_styleNumberFormat.SetLocal(value))
                NotifyPropertyChanged(NumberFormatArgs);
        }
    }

    /// <summary>
    /// Gets or sets the numeric culture name. An empty name selects the invariant culture.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string CultureName
    {
        get => _styleCultureName.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != CultureName)
                _ = System.Globalization.CultureInfo.GetCultureInfo(value);
            if (_styleCultureName.SetLocal(value))
                NotifyPropertyChanged(CultureNameArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ValueBar";

    /// <summary>
    /// Gets the draggable thumb in root-logical coordinates.
    /// </summary>
    public Bounds2 ThumbBounds
    {
        get
        {
            Bounds2 b = ContentBounds;
            float width = MathF.Min(ThumbWidth, b.Width);
            return new Bounds2(b.X + MathF.Max(0, b.Width - width) * Fraction, b.Y + 3, width, MathF.Max(0, b.Height - 6));
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative pointer movement threshold in logical UI units before a drag begins; defaults to 4.
    /// </summary>
    [StyleProperty(Category = "Interaction", Min = 0, Step = 1, Unit = "px")]
    public float DragThreshold
    {
        get => _DragThreshold.Value;
        set
        {
            if (_DragThreshold.SetLocal(value))
                NotifyPropertyChanged(DragThresholdArgs);
        }
    }

    /// <summary>
    /// Gets or sets the positive width of the draggable thumb in logical UI units; defaults to 18.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ThumbWidth
    {
        get => _ThumbWidth.Value;
        set
        {
            if (_ThumbWidth.SetLocal(value))
                NotifyPropertyChanged(ThumbWidthArgs);
        }
    }

    /// <summary>Updates the numeric value from the active horizontal pointer gesture after its threshold is exceeded.</summary>
    /// <param name="point">The current pointer position in workspace coordinates.</param>
    private void UpdateDrag(Vector2 point)
    {
        Vector2 delta = point - _pressPosition;
        if (!IsDragging && delta.LengthSquared() >= DragThreshold * DragThreshold && delta.LengthSquared() > 0)
            IsDragging = true;
        if (!IsDragging)
            return;
        double length = Math.Max(0, ContentBounds.Width - MathF.Min(ThumbWidth, ContentBounds.Width));
        if (length > 0)
            Value = (float)Math.Clamp(_pressValue + delta.X / length * ((double)Maximum - Minimum), Minimum, Maximum);
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var e = args.Input;
        if (e.Type == ControlInputEventType.PointerDown && e.Button == MouseButton.Left && !_armed)
        {
            _armed = true;
            _pointer = e.Pointer;
            _pressPosition = e.Position;
            _pressValue = Value;
            IsDragging = false;
            context.CapturePointer(this, _pointer);
            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.PointerMove && _armed && e.Pointer == _pointer)
        {
            UpdateDrag(e.Position);
            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.PointerUp && e.Button == MouseButton.Left && _armed && e.Pointer == _pointer)
        {
            UpdateDrag(e.Position);
            bool edit = !IsDragging && context.Workspace.PointerHits(this, e.Position);
            _armed = false;
            IsDragging = false;
            context.ReleasePointer(this, _pointer);
            args.Handled = true;
            if (edit)
                EditRequested?.Invoke(this, EventArgs.Empty);
        }
        else if (e.Type == ControlInputEventType.KeyDown && e.Key == Keys.Escape && _armed)
        {
            Value = Math.Clamp(_pressValue, Minimum, Maximum);
            _armed = false;
            IsDragging = false;
            context.ReleasePointer(this, _pointer);
            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.KeyDown && !_armed)
        {
            if (e.Key is Keys.Enter or Keys.F2 or Keys.Space)
            {
                if (!e.IsRepeat)
                    EditRequested?.Invoke(this, EventArgs.Empty);
                args.Handled = true;
                return;
            }

            double next = e.Key switch
            {
                Keys.Left or Keys.Down => (double)Value - SmallChange,
                Keys.Right or Keys.Up => (double)Value + SmallChange,
                Keys.PageDown => (double)Value - LargeChange,
                Keys.PageUp => (double)Value + LargeChange,
                Keys.Home => Minimum,
                Keys.End => Maximum,
                _ => double.NaN
            };
            if (!double.IsNaN(next))
            {
                Value = (float)Math.Clamp(next, Minimum, Maximum);
                args.Handled = true;
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnFocusLost()
    {
        if (!_armed)
            base.OnFocusLost();
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        _armed = false;
        IsDragging = false;
        base.OnInteractionCancelled();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        ValidateRange();
        if (!float.IsFinite(DragThreshold) || DragThreshold < 0 || !float.IsFinite(ThumbWidth) || ThumbWidth <= 0)
            throw new InvalidOperationException("Invalid value bar geometry.");
        if (_displayValue != Value || _displayFormat != NumberFormat || _displayCulture != CultureName)
        {
            _displayValue = Value;
            _text = Value.ToString(NumberFormat, System.Globalization.CultureInfo.GetCultureInfo(CultureName));
            _displayFormat = NumberFormat;
            _displayCulture = CultureName;
        }

        _textSize = (GetFont(context)).Measure(_text);
        return new Size2(MathF.Max(90, _textSize.Width + 20), MathF.Max(28, _textSize.Height + 8));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b) => _textPosition = new Vector2(b.X - Bounds.X + (b.Width - _textSize.Width) / 2, b.Y - Bounds.Y + (b.Height - _textSize.Height) / 2);

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        string state = !IsAvailable() ? "Disabled" : IsDragging ? "Pressed" : IsPointerOver ? "Hover" : "Normal";
        if (!context.DrawSkinPart(this, "Background", LocalBounds, state))
        {
            context.FillRectangle(LocalBounds, Background);
            context.StrokeRectangle(LocalBounds, BorderColor, MathF.Max(1, BorderThickness));
        }

        Bounds2 b = ContentBounds;
        var fill = new Bounds2(b.X - Bounds.X + 3, b.Y - Bounds.Y + 3, MathF.Max(0, b.Width - 6) * Fraction, MathF.Max(0, b.Height - 6));
        if (!context.DrawSkinPart(this, "Fill", fill, state))
            context.FillRectangle(fill, IsAvailable() ? HoverBackground : DisabledBackground);
        Bounds2 thumb = ThumbBounds;
        thumb = new Bounds2(thumb.X - Bounds.X, thumb.Y - Bounds.Y, thumb.Width, thumb.Height);
        if (!context.DrawSkinPart(this, "Thumb", thumb, state))
            context.FillRectangle(thumb, IsAvailable() ? PressedBackground : DisabledBackground);
        context.DrawText(GetFont(context), _text, _textPosition, IsAvailable() ? TextColor : DisabledTextColor);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(NumberFormat):
                    if (_styleNumberFormat.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(NumberFormatArgs);
                    break;
                case nameof(CultureName):
                    if (_styleCultureName.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(CultureNameArgs);
                    break;
                case nameof(DragThreshold):
                    if (_DragThreshold.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(DragThresholdArgs);
                    break;
                case nameof(ThumbWidth):
                    if (_ThumbWidth.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ThumbWidthArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(NumberFormat) => _styleNumberFormat.HasLocalValue,
        nameof(CultureName) => _styleCultureName.HasLocalValue,
        nameof(DragThreshold) => _DragThreshold.HasLocalValue,
        nameof(ThumbWidth) => _ThumbWidth.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(NumberFormat):
                if (_styleNumberFormat.ClearLocal())
                    NotifyPropertyChanged(NumberFormatArgs);
                return;
            case nameof(CultureName):
                if (_styleCultureName.ClearLocal())
                    NotifyPropertyChanged(CultureNameArgs);
                return;
            case nameof(DragThreshold):
                if (_DragThreshold.ClearLocal())
                    NotifyPropertyChanged(DragThresholdArgs);
                break;
            case nameof(ThumbWidth):
                if (_ThumbWidth.ClearLocal())
                    NotifyPropertyChanged(ThumbWidthArgs);
                break;
            default:
                base.ResetStyleProperty(property);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _styleNumberFormat.BeginStyle("0.###");
        _styleCultureName.BeginStyle(string.Empty);
        _DragThreshold.BeginStyle(4);
        _ThumbWidth.BeginStyle(18);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleNumberFormat.CommitStyle())
            NotifyPropertyChanged(NumberFormatArgs);
        if (_styleCultureName.CommitStyle())
            NotifyPropertyChanged(CultureNameArgs);
        if (_DragThreshold.CommitStyle())
            NotifyPropertyChanged(DragThresholdArgs);
        if (_ThumbWidth.CommitStyle())
            NotifyPropertyChanged(ThumbWidthArgs);
    }
}

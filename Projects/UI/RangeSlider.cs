using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Selects an ordered numeric interval using two independently adjustable thumbs.</summary>
public sealed partial class RangeSlider : RangeControlBase
{
    /// <summary>Identifies changes to the lower endpoint.</summary>
    private static readonly PropertyChangedEventArgs LowerValueChangedArgs = new(nameof(LowerValue));

    /// <summary>Identifies changes to the orientation.</summary>
    private static readonly PropertyChangedEventArgs OrientationChangedArgs = new(nameof(Orientation));

    /// <summary>Identifies changes to the thumb size.</summary>
    private static readonly PropertyChangedEventArgs ThumbSizeChangedArgs = new(nameof(ThumbSize));

    /// <summary>Identifies changes to the track thickness.</summary>
    private static readonly PropertyChangedEventArgs TrackThicknessChangedArgs = new(nameof(TrackThickness));

    /// <summary>Identifies changes to the upper endpoint.</summary>
    private static readonly PropertyChangedEventArgs UpperValueChangedArgs = new(nameof(UpperValue));

    /// <summary>Identifies the pointer currently dragging a thumb.</summary>
    private ControlPointer? _dragPointer;

    /// <summary>Stores the selected layout axis.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

    /// <summary>Stores the styled or locally assigned thumb dimensions.</summary>
    private StyleProperty<Size2> _styleThumbSize = new(new Size2(24));

    /// <summary>Stores the requested lower endpoint.</summary>
    private StyleProperty<float> _styleLowerValue = new(0f);

    /// <summary>Stores the track thickness.</summary>
    private StyleProperty<float> _styleTrackThickness = new(8f);

    /// <summary>Stores the requested upper endpoint.</summary>
    private StyleProperty<float> _styleUpperValue = new(100f);

    /// <summary>Whether the upper thumb is selected for input.</summary>
    private bool _activeUpper;

    /// <summary>Whether a drag from overlapping thumbs must select its direction.</summary>
    private bool _chooseOnDrag;

    /// <summary>Stores the pointer offset from the dragged thumb center.</summary>
    private float _grabOffset;

    /// <summary>Stores the last lower endpoint reported to subscribers.</summary>
    private float _notifiedLower;

    /// <summary>Stores the last upper endpoint reported to subscribers.</summary>
    private float _notifiedUpper = 100f;

    /// <summary>Occurs when either effective endpoint changes.</summary>
    public event EventHandler? ValueChanged;

    /// <summary>Initializes a slider covering the default range.</summary>
    public RangeSlider() : base()
    {
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(RangeSlider);

    /// <summary>Gets or sets the lower endpoint, snapped to the step and constrained not to exceed the upper endpoint.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is not finite.</exception>
    [StyleProperty(Category = "Behavior")]
    public float LowerValue
    {
        get
        {
            ValidateRange();
            return MathF.Min(NormalizeValue(_styleLowerValue.Value), UpperValue);
        }
        set
        {
            VerifyTreeMutation();
            ValidateFinite(value);
            ValidateRange();
            _styleLowerValue.SetLocal(MathF.Min(NormalizeValue(value), UpperValue));
            NotifyValues();
        }
    }

    /// <summary>Gets or sets the upper endpoint, snapped to the step and constrained not to fall below the lower endpoint.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is not finite.</exception>
    [StyleProperty(Category = "Behavior")]
    public float UpperValue
    {
        get
        {
            ValidateRange();
            return NormalizeValue(_styleUpperValue.Value);
        }
        set
        {
            VerifyTreeMutation();
            ValidateFinite(value);
            ValidateRange();
            _styleUpperValue.SetLocal(MathF.Max(NormalizeValue(value), LowerValue));
            NotifyValues();
        }
    }

    /// <summary>Gets or sets the horizontal or vertical axis of the slider.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not (Orientation.Horizontal or Orientation.Vertical))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the thumb width and height in logical UI units. Both default to 24.</summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Size2 ThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            VerifyTreeMutation();
            ValidateSize(value, false);
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeChangedArgs);
        }
    }

    /// <summary>Gets or sets the track thickness in logical UI units. Defaults to 8.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TrackThickness
    {
        get => _styleTrackThickness.Value;
        set
        {
            VerifyTreeMutation();
            ValidateFinite(value);
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleTrackThickness.SetLocal(value))
                NotifyPropertyChanged(TrackThicknessChangedArgs);
        }
    }

    /// <summary>Gets the lower thumb bounds in workspace layout coordinates.</summary>
    public Bounds2 LowerThumbBounds => GetThumbBounds(LowerValue);

    /// <summary>Gets the upper thumb bounds in workspace layout coordinates.</summary>
    public Bounds2 UpperThumbBounds => GetThumbBounds(UpperValue);

    /// <summary>Gets whether the slider uses a horizontal layout.</summary>
    private bool IsHorizontal => Orientation == Orientation.Horizontal;

    /// <summary>Gets the thumb extent along the slider axis.</summary>
    private float ThumbExtent => IsHorizontal ? ThumbSize.Width : ThumbSize.Height;

    /// <summary>Sets both finite endpoints together without depending on their previous values.</summary>
    /// <param name="lower">The requested lower endpoint.</param>
    /// <param name="upper">The requested upper endpoint.</param>
    /// <exception cref="ArgumentOutOfRangeException">An endpoint is nonfinite or lower exceeds upper.</exception>
    public void SetValues(float lower, float upper)
    {
        VerifyTreeMutation();
        ValidateFinite(lower);
        ValidateFinite(upper);
        if (lower > upper)
            throw new ArgumentOutOfRangeException(nameof(lower));
        ValidateRange();
        _styleLowerValue.SetLocal(NormalizeValue(lower));
        _styleUpperValue.SetLocal(NormalizeValue(upper));
        NotifyValues();
    }

    /// <inheritdoc/>
    protected override void ValidateRange()
    {
        base.ValidateRange();
        if (!float.IsFinite(_styleLowerValue.Value) || !float.IsFinite(_styleUpperValue.Value) ||
            Orientation is not (Orientation.Horizontal or Orientation.Vertical) ||
            !float.IsFinite(TrackThickness) || TrackThickness < 0)
            throw new InvalidOperationException("Invalid range slider configuration.");
        ValidateSize(ThumbSize, false);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(Orientation))
            RefreshVisualBrushes();

        if (notification.PropertyName is nameof(LowerValue) or nameof(UpperValue))
            InvalidateVisual();
        else
            base.OnPropertyChanged(notification);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed) => NotifyValues();

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        ValidateRange();
        return IsHorizontal ? new Size2(MathF.Max(120, ThumbSize.Width), MathF.Max(24, MathF.Max(ThumbSize.Height, TrackThickness))) :
            new Size2(MathF.Max(24, MathF.Max(ThumbSize.Width, TrackThickness)), MathF.Max(120, ThumbSize.Height));
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type == ControlInputEventType.PointerDown && input.Button == MouseButton.Left && _dragPointer is null)
        {
            float axis = Axis(input.Position);
            float lowerCenter = Center(LowerThumbBounds), upperCenter = Center(UpperThumbBounds);
            _activeUpper = MathF.Abs(axis - upperCenter) < MathF.Abs(axis - lowerCenter) ||
                MathF.Abs(axis - upperCenter) == MathF.Abs(axis - lowerCenter) && _activeUpper;
            Bounds2 thumb = _activeUpper ? UpperThumbBounds : LowerThumbBounds;
            _grabOffset = Contains(thumb, input.Position.X, input.Position.Y) ? axis - Center(thumb) : 0;
            _chooseOnDrag = LowerValue == UpperValue;
            _dragPointer = input.Pointer;
            context.CapturePointer(this);
            Position(axis);
            args.Handled = true;
        }
        else if (_dragPointer == input.Pointer)
        {
            if (input.Type == ControlInputEventType.PointerMove)
            {
                Position(Axis(input.Position));
                args.Handled = true;
            }
            else if (input.Type == ControlInputEventType.PointerUp && input.Button == MouseButton.Left)
            {
                Position(Axis(input.Position));
                _dragPointer = null;
                _chooseOnDrag = false;
                context.ReleasePointer(this);
                args.Handled = true;
            }
        }

        if (!args.Handled && input.Type == ControlInputEventType.KeyDown)
        {
            if (input.Key == Keys.Space)
            {
                if (!input.IsRepeat)
                    _activeUpper = !_activeUpper;
            }
            else
            {
                float value = _activeUpper ? UpperValue : LowerValue;
                float small = MathF.Max(SmallChange, Step), large = MathF.Max(LargeChange, Step);
                double next = input.Key switch
                {
                    Keys.Left or Keys.Down => (double)value - small,
                    Keys.Right or Keys.Up => (double)value + small,
                    Keys.PageDown => (double)value - large,
                    Keys.PageUp => (double)value + large,
                    Keys.Home => Minimum,
                    Keys.End => Maximum,
                    _ => double.NaN
                };
                if (double.IsNaN(next))
                    return;
                SetActiveValue((float)Math.Clamp(next, Minimum, Maximum));
            }
            args.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        _dragPointer = null;
        _chooseOnDrag = false;
        InvalidateVisual();
    }

    /// <inheritdoc/>
    internal override bool UsesControlSkinPart(string part) => part is not ("Track" or "Fill");

    /// <inheritdoc/>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        CollectSkinStyleBrushes(IsHorizontal ? "RangeSlider.Horizontal" : "RangeSlider.Vertical", brushes, "Track");
        CollectSkinStyleBrushes(IsHorizontal ? "RangeSlider.Horizontal" : "RangeSlider.Vertical", brushes, "Fill");
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        Bounds2 lower = LowerThumbBounds, upper = UpperThumbBounds;
        Bounds2 content = ContentBounds;
        float thickness = TrackThickness;
        float start = IsHorizontal ? content.X + ThumbExtent / 2 : content.Y + ThumbExtent / 2;
        float length = MathF.Max(0, (IsHorizontal ? content.Width : content.Height) - ThumbExtent);
        var track = IsHorizontal ? new Bounds2(start, content.Y + (content.Height - thickness) / 2, length, thickness) :
            new Bounds2(content.X + (content.Width - thickness) / 2, start, thickness, length);
        float lo = Center(lower), hi = Center(upper);
        var fill = IsHorizontal ? new Bounds2(lo, track.Y, MathF.Max(0, hi - lo), thickness) :
            new Bounds2(track.X, hi, thickness, MathF.Max(0, lo - hi));
        string variant = IsHorizontal ? "RangeSlider.Horizontal" : "RangeSlider.Vertical";
        if (!context.DrawSkinStylePart(variant, "Track", Local(track), "Normal"))
            context.FillRectangle(Local(track), new Color(30, 38, 50));
        if (hi != lo && !context.DrawSkinStylePart(variant, "Fill", Local(fill), IsAvailable() ? "Normal" : "Disabled"))
            context.FillRectangle(Local(fill), IsAvailable() ? new Color(65, 199, 223) : Color.Gray);

        DrawThumb(context, _activeUpper ? lower : upper, false);
        DrawThumb(context, _activeUpper ? upper : lower, true);
    }

    /// <summary>Draws a thumb using the shared slider skin and highlights the selected thumb.</summary>
    /// <param name="context">The control drawing context.</param>
    /// <param name="bounds">The thumb bounds in layout coordinates.</param>
    /// <param name="active">Whether this is the selected thumb.</param>
    private void DrawThumb(ControlDrawContext context, Bounds2 bounds, bool active)
    {
        Bounds2 local = Local(bounds);
        string state = !IsAvailable() ? "Disabled" : active && _dragPointer is not null ? "Pressed" : active && IsPointerOver ? "Hover" : "Normal";
        if (!context.DrawSkinPart(this, "Thumb", local, state))
            context.FillRectangle(local, !IsAvailable() ? Color.Gray : active && IsFocused ? new Color(65, 199, 223) : Color.LightGray);
        if (active && IsFocused && ShowFocusVisual)
            context.DrawSkinPart(this, "ThumbFocus", local, "Focused");
    }

    /// <summary>Computes the thumb geometry for an effective endpoint.</summary>
    /// <param name="value">The normalized range value.</param>
    /// <returns>The thumb rectangle in layout coordinates.</returns>
    private Bounds2 GetThumbBounds(float value)
    {
        Bounds2 b = ContentBounds;
        Size2 size = ThumbSize;
        float fraction = Maximum == Minimum ? 0 : (float)(((double)value - Minimum) / ((double)Maximum - Minimum));
        return IsHorizontal ? new Bounds2(b.X + MathF.Max(0, b.Width - size.Width) * fraction, b.Y + (b.Height - size.Height) / 2, size.Width, size.Height) :
            new Bounds2(b.X + (b.Width - size.Width) / 2, b.Y + MathF.Max(0, b.Height - size.Height) * (1 - fraction), size.Width, size.Height);
    }

    /// <summary>Updates the active endpoint from the pointer axis coordinate.</summary>
    /// <param name="axis">The pointer coordinate in layout space.</param>
    private void Position(float axis)
    {
        Bounds2 b = ContentBounds;
        float length = (IsHorizontal ? b.Width : b.Height) - ThumbExtent;
        if (length <= 0)
            return;
        double fraction = (axis - _grabOffset - (IsHorizontal ? b.X : b.Y) - ThumbExtent / 2) / length;
        if (!IsHorizontal)
            fraction = 1 - fraction;
        float value = NormalizeValue((float)(Minimum + Math.Clamp(fraction, 0, 1) * ((double)Maximum - Minimum)));
        if (_chooseOnDrag && value != LowerValue)
        {
            _activeUpper = value > LowerValue;
            _chooseOnDrag = false;
        }
        SetActiveValue(value);
    }

    /// <summary>Assigns the selected endpoint.</summary>
    /// <param name="value">The requested value.</param>
    private void SetActiveValue(float value)
    {
        if (_activeUpper)
            UpperValue = value;
        else
            LowerValue = value;
    }

    /// <summary>Raises notifications for effective endpoint changes.</summary>
    private void NotifyValues()
    {
        float lower = LowerValue, upper = UpperValue;
        bool lowerChanged = lower != _notifiedLower, upperChanged = upper != _notifiedUpper;
        _notifiedLower = lower;
        _notifiedUpper = upper;
        if (lowerChanged)
            NotifyPropertyChanged(LowerValueChangedArgs);
        if (upperChanged)
            NotifyPropertyChanged(UpperValueChangedArgs);
        if (lowerChanged || upperChanged)
            ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Gets the pointer coordinate along the layout axis.</summary>
    /// <param name="point">The layout position.</param>
    /// <returns>The axis coordinate.</returns>
    private float Axis(Vector2 point) => IsHorizontal ? point.X : point.Y;

    /// <summary>Gets the center coordinate along the layout axis.</summary>
    /// <param name="bounds">The layout bounds.</param>
    /// <returns>The center coordinate.</returns>
    private float Center(Bounds2 bounds) => IsHorizontal ? bounds.X + bounds.Width / 2 : bounds.Y + bounds.Height / 2;

    /// <summary>Converts workspace layout bounds to control-local drawing bounds.</summary>
    /// <param name="bounds">The layout bounds.</param>
    /// <returns>The local drawing rectangle.</returns>
    private Bounds2 Local(Bounds2 bounds) => new(bounds.X - Bounds.X, bounds.Y - Bounds.Y, bounds.Width, bounds.Height);

    /// <summary>Rejects nonfinite numeric assignments.</summary>
    /// <param name="value">The value to validate.</param>
    private static void ValidateFinite(float value)
    {
        if (!float.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(LowerValue):
                    _styleLowerValue.Apply(Converters.Convert<float>("Single", entry.Value));
                    break;
                case nameof(UpperValue):
                    _styleUpperValue.Apply(Converters.Convert<float>("Single", entry.Value));
                    break;
                case nameof(Orientation):
                    if (_styleOrientation.Apply(Converters.Convert<Orientation>("Orientation", entry.Value)))
                        NotifyPropertyChanged(OrientationChangedArgs);
                    break;
                case nameof(ThumbSize):
                    if (_styleThumbSize.Apply(Converters.Convert<Size2>("Size2", entry.Value)))
                        NotifyPropertyChanged(ThumbSizeChangedArgs);
                    break;
                case nameof(TrackThickness):
                    if (_styleTrackThickness.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(TrackThicknessChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(LowerValue) => _styleLowerValue.HasLocalValue,
        nameof(UpperValue) => _styleUpperValue.HasLocalValue,
        nameof(Orientation) => _styleOrientation.HasLocalValue,
        nameof(ThumbSize) => _styleThumbSize.HasLocalValue,
        nameof(TrackThickness) => _styleTrackThickness.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(LowerValue):
                if (_styleLowerValue.ClearLocal())
                    NotifyValues();
                break;
            case nameof(UpperValue):
                if (_styleUpperValue.ClearLocal())
                    NotifyValues();
                break;
            case nameof(Orientation):
                if (_styleOrientation.ClearLocal())
                    NotifyPropertyChanged(OrientationChangedArgs);
                break;
            case nameof(ThumbSize):
                if (_styleThumbSize.ClearLocal())
                    NotifyPropertyChanged(ThumbSizeChangedArgs);
                break;
            case nameof(TrackThickness):
                if (_styleTrackThickness.ClearLocal())
                    NotifyPropertyChanged(TrackThicknessChangedArgs);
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
        _styleLowerValue.BeginStyle(0f);
        _styleUpperValue.BeginStyle(100f);
        _styleOrientation.BeginStyle(Orientation.Horizontal);
        _styleThumbSize.BeginStyle(new Size2(24));
        _styleTrackThickness.BeginStyle(8f);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        _styleLowerValue.CommitStyle();
        _styleUpperValue.CommitStyle();
        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleThumbSize.CommitStyle())
            NotifyPropertyChanged(ThumbSizeChangedArgs);
        if (_styleTrackThickness.CommitStyle())
            NotifyPropertyChanged(TrackThicknessChangedArgs);
        NotifyValues();
    }
}

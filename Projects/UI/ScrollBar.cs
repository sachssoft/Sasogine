using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// An independent scrollbar with arrow, page and thumb interaction.
/// </summary>
public sealed partial class ScrollBar : OrientedRangeControl
{
    /// <summary>Identifies changes to MinimumThumbExtent.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumThumbExtentChangedArgs = new(nameof(MinimumThumbExtent));

    /// <summary>Identifies changes to ScrollBarThickness.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ScrollBarThicknessChangedArgs = new(nameof(ScrollBarThickness));

    /// <summary>Identifies changes to ViewportSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ViewportSizeChangedArgs = new(nameof(ViewportSize));

    /// <summary>Stores the styled or locally assigned minimum thumb extent.</summary>
    private StyleProperty<float> _styleMinimumThumbExtent = new(24f);

    /// <summary>Stores the styled or locally assigned scroll bar thickness.</summary>
    private StyleProperty<float> _styleScrollBarThickness = new(20f);

    /// <summary>Stores the styled or locally assigned viewport size.</summary>
    private StyleProperty<float> _styleViewportSize = new(0f);

    /// <summary>Indicates whether a pointer is currently dragging the thumb.</summary>
    private bool _dragging;

    /// <summary>Tracks the elapsed duration of the active arrow-button hold.</summary>
    private double _held;

    /// <summary>Stores the elapsed hold time at which the next arrow-button repeat is due.</summary>
    private double _nextRepeat;

    /// <summary>Stores the pointer offset from the beginning of the grabbed thumb.</summary>
    private float _grab;

    /// <summary>Stores the signed direction of arrow-button repetition, or zero when idle.</summary>
    private int _repeat;

    /// <summary>
    /// Initializes a new scroll bar instance.
    /// </summary>
    public ScrollBar() : base()
    {
    }

    /// <summary>Builds the rectangle for a segment along the scrollbar axis.</summary>
    /// <param name="offset">The offset along the scrollbar axis.</param>
    /// <param name="length">The length of the segment along the scrollbar axis.</param>
    /// <param name="absolute">Whether the rectangle uses workspace coordinates instead of control-local coordinates.</param>
    /// <returns>The bounds of the segment in the requested coordinate space.</returns>
    private Bounds2 AxisRect(float offset, float length, bool absolute = false)
    {
        var b = ContentBounds;
        float x = absolute ? b.X : Padding.Left, y = absolute ? b.Y : Padding.Top;
        return Orientation == Orientation.Horizontal ? new Bounds2(x + offset, y + 2, length, MathF.Max(0, b.Height - 4)) : new Bounds2(x + 2, y + offset, MathF.Max(0, b.Width - 4), length);
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ScrollBar";

    /// <summary>Gets whether this automatic scrollbar overlays its viewport on mouse hover.</summary>
    internal bool UsesHoverOverlay => Workspace?.ShowScrollBarsOnMouseHover == true && (Parent switch
    {
        ScrollViewer viewer when ReferenceEquals(this, viewer.HorizontalScrollBar) =>
            viewer.HorizontalScrollBarVisibility == ScrollBarVisibility.Auto,
        ScrollViewer viewer when ReferenceEquals(this, viewer.VerticalScrollBar) =>
            viewer.VerticalScrollBarVisibility == ScrollBarVisibility.Auto,
        ListBox => true,
        _ => false
    });

    /// <summary>Gets whether the scrollbar artwork is visible for the current pointer.</summary>
    /// <remarks>Custom artwork can use this property to match the native scrollbar.</remarks>
    public bool IsPresentationVisible
    {
        get
        {
            if (!IsVisible)
                return false;

            if (!UsesHoverOverlay || Workspace is not { } workspace)
                return true;

            return (workspace.HasMouseHover && Parent?.IsPointerOver == true) || ReferenceEquals(workspace.CapturedControl, this);
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative visible extent in the same units as the scroll range.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float ViewportSize
    {
        get => ConfigViewportSize;
        set => ConfigViewportSize = value;
    }

    /// <summary>Gets the content length along the scrollbar orientation.</summary>
    private float AxisLength => Orientation == Orientation.Horizontal ? ContentBounds.Width : ContentBounds.Height;

    /// <summary>Gets the extent reserved for each arrow button, limited to half the available length.</summary>
    private float Arrow => MathF.Min(ConfigScrollBarThickness, AxisLength / 2);

    /// <summary>Gets the nonnegative length of the track between the arrow buttons.</summary>
    private float TrackLength => MathF.Max(0, AxisLength - 2 * Arrow);

    /// <summary>Gets the thumb length proportional to the viewport size and constrained by the minimum extent and track length.</summary>
    private float ThumbLength
    {
        get
        {
            double range = (double)Maximum - Minimum;
            float ratio = range + ViewportSize <= 0 ? 1 : (float)(ViewportSize / (range + ViewportSize));
            return Math.Clamp(TrackLength * ratio, MathF.Min(ConfigMinimumThumbExtent, TrackLength), TrackLength);
        }
    }

    /// <summary>Gets the thumb offset along the scrollbar axis, including the leading arrow.</summary>
    private float ThumbStart => Arrow + (TrackLength - ThumbLength) * Fraction;

    /// <summary>
    /// Gets the current thumb bounds in workspace coordinates.
    /// </summary>
    public Bounds2 ThumbBounds => AxisRect(ThumbStart, ThumbLength, true);

    /// <summary>Gets or sets the viewport size stored in the style property.</summary>
    internal float ConfigViewportSize
    {
        get => _styleViewportSize.Value;
        set
        {
            if (_styleViewportSize.SetLocal(value))
                NotifyPropertyChanged(ViewportSizeChangedArgs);
        }
    }

    /// <summary>Gets or sets the minimum thumb extent stored in the style property.</summary>
    internal float ConfigMinimumThumbExtent
    {
        get => _styleMinimumThumbExtent.Value;
        set
        {
            if (_styleMinimumThumbExtent.SetLocal(value))
                NotifyPropertyChanged(MinimumThumbExtentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the minimum thumb length along the scrollbar axis in logical UI units; defaults to 24.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float MinimumThumbExtent
    {
        get => ConfigMinimumThumbExtent;
        set => ConfigMinimumThumbExtent = value;
    }

    /// <summary>Gets or sets the thickness stored in the style property.</summary>
    internal float ConfigScrollBarThickness
    {
        get => _styleScrollBarThickness.Value;
        set
        {
            if (_styleScrollBarThickness.SetLocal(value))
                NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the scrollbar thickness in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ScrollBarThickness
    {
        get => ConfigScrollBarThickness;
        set => ConfigScrollBarThickness = value;
    }

    /// <summary>Converts a workspace pointer position to a scrollbar-axis offset.</summary>
    /// <param name="p">The pointer position in workspace coordinates.</param>
    /// <returns>The offset from the start of the content along its axis.</returns>
    private float Coordinate(Vector2 p) => Orientation == Orientation.Horizontal ? p.X - ContentBounds.X : p.Y - ContentBounds.Y;

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(Value))
        {
            InvalidateVisual();
            return;
        }

        base.OnPropertyChanged(notification);
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        ValidateRange();
        if (!float.IsFinite(ViewportSize) || ViewportSize < 0)
            throw new InvalidOperationException("Invalid scrollbar viewport.");
        float t = ConfigScrollBarThickness;
        if (!float.IsFinite(t) || t <= 0)
            throw new InvalidOperationException("Invalid scrollbar thickness.");
        return Orientation == Orientation.Horizontal ? new Size2(120, t) : new Size2(t, 120);
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        float p = Coordinate(input.Position);
        if (input.Type == ControlInputEventType.KeyDown)
        {
            switch (input.Key)
            {
                case Keys.Left:
                case Keys.Up:
                    AdjustValue(-MathF.Max(SmallChange, Step));
                    break;
                case Keys.Right:
                case Keys.Down:
                    AdjustValue(MathF.Max(SmallChange, Step));
                    break;
                case Keys.PageUp:
                    AdjustValue(-MathF.Max(LargeChange, Step));
                    break;
                case Keys.PageDown:
                    AdjustValue(MathF.Max(LargeChange, Step));
                    break;
                default:
                    base.OnInput(context, args);
                    return;
            }

            args.Handled = true;
            return;
        }

        if (input.Type == ControlInputEventType.PointerDown && input.Button == MouseButton.Left)
        {
            context.CapturePointer(this);
            _held = 0;
            _nextRepeat = .4;
            if (p < Arrow)
            {
                _repeat = -1;
                AdjustValue(-MathF.Max(SmallChange, Step));
            }
            else if (p >= AxisLength - Arrow)
            {
                _repeat = 1;
                AdjustValue(MathF.Max(SmallChange, Step));
            }
            else if (p >= ThumbStart && p < ThumbStart + ThumbLength)
            {
                _grab = p - ThumbStart;
                _dragging = true;
            }
            else
                AdjustValue((p < ThumbStart ? -1 : 1) * (double)MathF.Max(LargeChange, Step));
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerMove && _dragging)
        {
            float length = TrackLength - ThumbLength;
            if (length > 0)
                SetFraction((p - Arrow - _grab) / length);
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerUp && input.Button == MouseButton.Left)
        {
            if (_dragging && TrackLength > ThumbLength)
                SetFraction((p - Arrow - _grab) / (TrackLength - ThumbLength));
            context.ReleasePointer(this);
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerWheel)
        {
            float oldValue = Value;
            AdjustValue(-(double)input.WheelDelta / 120 * MathF.Max(SmallChange, Step));
            args.Handled = Value != oldValue;
        }
        else
            base.OnInput(context, args);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        if (_repeat == 0)
            return;
        _held += elapsed.TotalSeconds;
        int repeats = 0;
        while (_held >= _nextRepeat && repeats++ < 100)
        {
            AdjustValue(_repeat * (double)MathF.Max(SmallChange, Step));
            _nextRepeat += .06;
        }

        if (repeats >= 100)
            _nextRepeat = _held + .06;
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        _dragging = false;
        _repeat = 0;
    }

    /// <inheritdoc/>
    internal override bool UsesControlSkinPart(string part) => part is not ("Track" or "Thumb" or "DecreaseButton" or "IncreaseButton" or "DecreaseGlyph" or "IncreaseGlyph");

    /// <inheritdoc/>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        CollectSkinStyleBrushes(Orientation == Orientation.Horizontal ? "ScrollBar.Horizontal" : "ScrollBar.Vertical", brushes);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        string style = Orientation == Orientation.Horizontal ? "ScrollBar.Horizontal" : "ScrollBar.Vertical";
        string state = !IsAvailable() ? "Disabled" : _dragging ? "Pressed" : IsPointerOver ? "Hover" : "Normal";
        if (!context.DrawSkinStylePart(style, "Track", AxisRect(Arrow, TrackLength)))
            context.FillRectangle(AxisRect(Arrow, TrackLength), new Color(20, 26, 36));
        if (!context.DrawSkinStylePart(style, "Thumb", AxisRect(ThumbStart, ThumbLength), state))
            context.FillRectangle(AxisRect(ThumbStart, ThumbLength), new Color(90, 120, 145));
        for (int i = 0; i < 2; i++)
        {
            bool end = i == 1;
            Bounds2 b = AxisRect(end ? AxisLength - Arrow : 0, Arrow);
            context.DrawSkinStylePart(style, end ? "IncreaseButton" : "DecreaseButton", b, state);
            bool enabled = IsAvailable();
            Brush foreground = enabled ? ConfigForeground : ConfigDisabledForeground;
            if (!(enabled || foreground.TryGetColor(out _)) ||
                !context.DrawSkinStylePart(style, end ? "IncreaseGlyph" : "DecreaseGlyph", b, "Normal", enabled ? Color.White : foreground.ToColor()))
                ControlGlyph.DrawArrow(context, b, Orientation == Orientation.Vertical, end, foreground);
        }
    }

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
                case nameof(ViewportSize):
                    if (_styleViewportSize.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ViewportSizeChangedArgs);
                    break;
                case nameof(MinimumThumbExtent):
                    if (_styleMinimumThumbExtent.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinimumThumbExtentChangedArgs);
                    break;
                case nameof(ScrollBarThickness):
                    if (_styleScrollBarThickness.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(ViewportSize):
                return _styleViewportSize.HasLocalValue;
            case nameof(MinimumThumbExtent):
                return _styleMinimumThumbExtent.HasLocalValue;
            case nameof(ScrollBarThickness):
                return _styleScrollBarThickness.HasLocalValue;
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
            case nameof(ViewportSize):
                if (_styleViewportSize.ClearLocal())
                    NotifyPropertyChanged(ViewportSizeChangedArgs);
                return;
            case nameof(MinimumThumbExtent):
                if (_styleMinimumThumbExtent.ClearLocal())
                    NotifyPropertyChanged(MinimumThumbExtentChangedArgs);
                return;
            case nameof(ScrollBarThickness):
                if (_styleScrollBarThickness.ClearLocal())
                    NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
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
        if (_styleViewportSize.BeginStyle(0f))
            NotifyPropertyChanged(ViewportSizeChangedArgs);
        if (_styleMinimumThumbExtent.BeginStyle(24f))
            NotifyPropertyChanged(MinimumThumbExtentChangedArgs);
        if (_styleScrollBarThickness.BeginStyle(20f))
            NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleViewportSize.CommitStyle())
            NotifyPropertyChanged(ViewportSizeChangedArgs);
        if (_styleMinimumThumbExtent.CommitStyle())
            NotifyPropertyChanged(MinimumThumbExtentChangedArgs);
        if (_styleScrollBarThickness.CommitStyle())
            NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
    }
}

using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A draggable horizontal or vertical scalar slider.
/// </summary>
public sealed partial class Slider : OrientedRangeControl
{
    /// <summary>Identifies changes to ThumbSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ThumbSizeChangedArgs = new(nameof(ThumbSize));

    /// <summary>Identifies changes to TrackThickness.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TrackThicknessChangedArgs = new(nameof(TrackThickness));

    /// <summary>Stores the styled or locally assigned thumb size.</summary>
    private StyleProperty<Size2> _styleThumbSize = new(new Size2(24));

    /// <summary>Stores the styled or locally assigned track thickness.</summary>
    private StyleProperty<float> _styleTrackThickness = new(8f);

    /// <summary>Stores the pointer currently dragging the thumb.</summary>
    private ControlPointer? _dragPointer;

    /// <summary>Stores the pointer offset from the center of the grabbed thumb.</summary>
    private float _grabOffset;

    /// <summary>
    /// Initializes a new slider instance.
    /// </summary>
    public Slider() : base()
    {
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Slider";

    /// <summary>Gets the configured thumb size along the slider orientation.</summary>
    private float ThumbExtent => Orientation == Orientation.Horizontal ? ConfigThumbSize.Width : ConfigThumbSize.Height;

    /// <summary>
    /// Gets the current thumb bounds in workspace coordinates.
    /// </summary>
    public Bounds2 ThumbBounds
    {
        get
        {
            Size2 size = ConfigThumbSize;
            Bounds2 b = ContentBounds;
            return Orientation == Orientation.Horizontal ? new Bounds2(b.X + MathF.Max(0, b.Width - size.Width) * Fraction, b.Y + (b.Height - size.Height) / 2, size.Width, size.Height) : new Bounds2(b.X + (b.Width - size.Width) / 2, b.Y + MathF.Max(0, b.Height - size.Height) * (1 - Fraction), size.Width, size.Height);
        }
    }

    /// <summary>Gets or sets the track thickness stored in the style property.</summary>
    internal float ConfigTrackThickness
    {
        get => _styleTrackThickness.Value;
        set
        {
            if (_styleTrackThickness.SetLocal(value))
                NotifyPropertyChanged(TrackThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the thickness of the slider track in logical UI units; defaults to 8.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TrackThickness
    {
        get => ConfigTrackThickness;
        set => ConfigTrackThickness = value;
    }

    /// <summary>Gets or sets the thumb dimensions stored in the style property.</summary>
    internal Size2 ConfigThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the slider thumb width and height in logical UI units; both default to 24.
    /// </summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Size2 ThumbSize
    {
        get => ConfigThumbSize;
        set => ConfigThumbSize = value;
    }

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
        Size2 size = ConfigThumbSize;
        ValidateSize(size, false);
        if (!float.IsFinite(ConfigTrackThickness) || ConfigTrackThickness < 0)
            throw new InvalidOperationException("Invalid slider track thickness.");
        return Orientation == Orientation.Horizontal ? new Size2(120, MathF.Max(size.Height, 24)) : new Size2(MathF.Max(size.Width, 24), 120);
    }

    /// <summary>Updates the slider value from the pointer position, taking thumb size and orientation into account.</summary>
    /// <param name="point">The pointer position in workspace coordinates.</param>
    private void Position(Vector2 point)
    {
        Bounds2 b = ContentBounds;
        bool horizontal = Orientation == Orientation.Horizontal;
        float length = (horizontal ? b.Width : b.Height) - ThumbExtent;
        if (length <= 0)
            return;
        double fraction = ((horizontal ? point.X - b.X : point.Y - b.Y) - ThumbExtent / 2 - _grabOffset) / length;
        SetFraction(horizontal ? fraction : 1 - fraction);
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type == ControlInputEventType.PointerDown && input.Button == MouseButton.Left && _dragPointer is null)
        {
            Bounds2 thumb = ThumbBounds;
            bool horizontal = Orientation == Orientation.Horizontal;
            bool grabbed = Contains(thumb, input.Position.X, input.Position.Y);
            _grabOffset = grabbed ? (horizontal ? input.Position.X - thumb.X : input.Position.Y - thumb.Y) - ThumbExtent / 2 : 0;
            _dragPointer = input.Pointer;
            context.CapturePointer(this);
            if (!grabbed)
                Position(input.Position);
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerMove && _dragPointer == input.Pointer)
        {
            Position(input.Position);
            args.Handled = true;
        }
        else if (input.Type == ControlInputEventType.PointerUp && input.Button == MouseButton.Left && _dragPointer == input.Pointer)
        {
            Position(input.Position);
            _dragPointer = null;
            context.ReleasePointer(this);
            args.Handled = true;
        }
        else
            base.OnInput(context, args);
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled() => _dragPointer = null;

    /// <inheritdoc/>
    internal override bool UsesControlSkinPart(string part) => part is not ("Track" or "Fill");

    /// <inheritdoc/>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        CollectSkinStyleBrushes(Orientation == Orientation.Horizontal ? "Slider.Horizontal" : "Slider.Vertical", brushes, "Track");
        CollectSkinStyleBrushes(Orientation == Orientation.Horizontal ? "Slider.Horizontal" : "Slider.Vertical", brushes, "Fill");
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        Bounds2 b = ContentBounds;
        float t = ConfigTrackThickness;
        bool horizontal = Orientation == Orientation.Horizontal;
        var track = horizontal ? new Bounds2(Padding.Left + ThumbExtent / 2, Padding.Top + (b.Height - t) / 2, MathF.Max(0, b.Width - ThumbExtent), t) : new Bounds2(Padding.Left + (b.Width - t) / 2, Padding.Top + ThumbExtent / 2, t, MathF.Max(0, b.Height - ThumbExtent));
        string variant = horizontal ? "Slider.Horizontal" : "Slider.Vertical";
        DrawVariant(context, variant, "Track", track, "Normal", new Color(30, 38, 50));
        var fill = horizontal ? new Bounds2(track.X, track.Y, track.Width * Fraction, track.Height) : new Bounds2(track.X, track.Bottom - track.Height * Fraction, track.Width, track.Height * Fraction);
        DrawVariant(context, variant, "Fill", fill, IsAvailable() ? "Normal" : "Disabled", new Color(65, 199, 223));
        Bounds2 thumb = ThumbBounds;
        thumb = new Bounds2(thumb.X - Bounds.X, thumb.Y - Bounds.Y, thumb.Width, thumb.Height);
        if (!context.DrawSkinPart(this, "Thumb", thumb, !IsAvailable() ? "Disabled" : _dragPointer is not null ? "Pressed" : IsPointerOver ? "Hover" : "Normal"))
            context.FillRectangle(thumb, Color.LightGray);
    }

    /// <summary>Draws the selected slider skin part, or fills its bounds with the fallback color.</summary>
    /// <param name="context">The current drawing context.</param>
    /// <param name="variant">The style identifier for the selected orientation.</param>
    /// <param name="part">The skin part identifier.</param>
    /// <param name="bounds">The control-local drawing bounds.</param>
    /// <param name="state">The requested skin state.</param>
    /// <param name="fallback">The fill color used when the skin part is unavailable.</param>
    private void DrawVariant(ControlDrawContext context, string variant, string part, Bounds2 bounds, string state, Color fallback)
    {
        if (!context.DrawSkinStylePart(variant, part, bounds, state))
            context.FillRectangle(bounds, fallback);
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
                case nameof(TrackThickness):
                    if (_styleTrackThickness.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(TrackThicknessChangedArgs);
                    break;
                case nameof(ThumbSize):
                    if (_styleThumbSize.Apply(Converters.Convert<Size2>("Size2", entry.Value)))
                        NotifyPropertyChanged(ThumbSizeChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(TrackThickness):
                return _styleTrackThickness.HasLocalValue;
            case nameof(ThumbSize):
                return _styleThumbSize.HasLocalValue;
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
            case nameof(TrackThickness):
                if (_styleTrackThickness.ClearLocal())
                    NotifyPropertyChanged(TrackThicknessChangedArgs);
                return;
            case nameof(ThumbSize):
                if (_styleThumbSize.ClearLocal())
                    NotifyPropertyChanged(ThumbSizeChangedArgs);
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
        if (_styleTrackThickness.BeginStyle(8f))
            NotifyPropertyChanged(TrackThicknessChangedArgs);
        if (_styleThumbSize.BeginStyle(new Size2(24)))
            NotifyPropertyChanged(ThumbSizeChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleTrackThickness.CommitStyle())
            NotifyPropertyChanged(TrackThicknessChangedArgs);
        if (_styleThumbSize.CommitStyle())
            NotifyPropertyChanged(ThumbSizeChangedArgs);
    }
}

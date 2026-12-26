using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A switch with a skinnable track and thumb; an indeterminate state displays only the track.
/// </summary>
public partial class ToggleSwitch : ToggleButton
{
    /// <summary>Identifies changes to TextSpacing.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextSpacingArgs = new(nameof(TextSpacing));

    /// <summary>Identifies changes to Thumb.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ThumbArgs = new(nameof(Thumb));

    /// <summary>Identifies changes to ThumbSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ThumbSizeArgs = new(nameof(ThumbSize));

    /// <summary>Identifies changes to TrackSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TrackSizeArgs = new(nameof(TrackSize));

    /// <summary>Stores the styled or locally assigned thumb brush.</summary>
    private StyleProperty<Brush> _styleThumb = new(Color.White.ToBrush());

    /// <summary>Stores the styled or locally assigned track size.</summary>
    private StyleProperty<Size2> _styleTrackSize = new(new Size2(52, 28));

    /// <summary>Stores the styled or locally assigned text spacing.</summary>
    private StyleProperty<float> _styleTextSpacing = new(10f);

    /// <summary>Stores the styled or locally assigned thumb size.</summary>
    private StyleProperty<float> _styleThumbSize = new(24f);

    /// <summary>Creates an unchecked switch with a horizontal track.</summary>
    public ToggleSwitch()
    {
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ToggleSwitch";

    /// <summary>Gets the track bounds in workspace coordinates.</summary>
    public Bounds2 TrackBounds => new(ContentBounds.X, ContentBounds.Y + (ContentBounds.Height - TrackSize.Height) / 2, TrackSize.Width, TrackSize.Height);

    /// <summary>Gets the thumb bounds in workspace coordinates; checked places the thumb on the right; a null checked state returns empty bounds.</summary>
    public Bounds2 ThumbBounds
    {
        get
        {
            if (IsChecked is null)
                return Bounds2.Zero;

            Bounds2 track = TrackBounds;
            float inset = (track.Height - ThumbSize) / 2;
            return new Bounds2(IsChecked == true ? track.Right - inset - ThumbSize : track.X + inset, track.Y + inset, ThumbSize, ThumbSize);
        }
    }

    /// <summary>Gets the checked or unchecked interaction state; a mixed value uses the unchecked track.</summary>
    private string SwitchState => IsChecked == true ? !IsAvailable() ? "Checked.Disabled" : IsHeld ? "Checked.Pressed" : IsPointerOver ? "Checked.Hover" : "Checked.Normal" : !IsAvailable() ? "Unchecked.Disabled" : IsHeld ? "Unchecked.Pressed" : IsPointerOver ? "Unchecked.Hover" : "Unchecked.Normal";

    /// <summary>Gets or sets the logical track size. Width must be at least its height; both dimensions must be positive.</summary>
    [StyleProperty(Category = "Appearance", Unit = "px")]
    public Size2 TrackSize
    {
        get => _styleTrackSize.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleTrackSize.SetLocal(value))
                NotifyPropertyChanged(TrackSizeArgs);
        }
    }

    /// <summary>Gets or sets the logical thumb diameter. It must be positive and fit inside the track.</summary>
    [StyleProperty(Category = "Appearance", Step = 1, Unit = "px")]
    public float ThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap between the track and optional content.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TextSpacing
    {
        get => _styleTextSpacing.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleTextSpacing.SetLocal(value))
                NotifyPropertyChanged(TextSpacingArgs);
        }
    }

    /// <summary>Gets or sets the enabled thumb brush. DisabledForeground is used when the switch is unavailable.</summary>
    [StyleProperty(Category = "Appearance")]
    public Brush Thumb
    {
        get => _styleThumb.Value;
        set
        {
            VerifyTreeMutation();
            ArgumentNullException.ThrowIfNull(value);

            if (_styleThumb.SetLocal(value))
                NotifyBrushChanged(ThumbArgs);
        }
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (!float.IsFinite(TrackSize.Width) || !float.IsFinite(TrackSize.Height) || TrackSize.Height <= 0 || TrackSize.Width < TrackSize.Height || !float.IsFinite(ThumbSize) || ThumbSize <= 0 || ThumbSize > TrackSize.Height || !float.IsFinite(TextSpacing) || TextSpacing < 0)
            throw new InvalidOperationException("ToggleSwitch dimensions must be finite and nonnegative, with a positive thumb fitting inside a horizontal track.");
        float offset = TrackSize.Width + (ContentPresenter is null ? 0 : TextSpacing);
        Size2 content = base.MeasureOverride(context, new Size2(MathF.Max(0, available.Width - offset), available.Height));
        return new Size2(offset + content.Width, MathF.Max(TrackSize.Height, content.Height));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        float offset = TrackSize.Width + (ContentPresenter is null ? 0 : TextSpacing);
        base.ArrangeOverride(new Bounds2(bounds.X + offset, bounds.Y, MathF.Max(0, bounds.Width - offset), bounds.Height));
    }

    /// <summary>Collects the effective brushes used by this control's visual presentation.</summary>
    /// <param name="brushes">The reference-identity set receiving non-null brushes.</param>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        brushes.Add(Thumb);
    }

    // Literal states avoid ToggleButton.SelectionState's concatenation in the draw loop.

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        string state = SwitchState;
        bool enabled = IsAvailable();
        Brush trackBrush = !enabled ? DisabledBackground : IsChecked == true ? PressedBackground : Background;

        Bounds2 track = TrackBounds, thumb = ThumbBounds;
        track = new Bounds2(track.X - Bounds.X, track.Y - Bounds.Y, track.Width, track.Height);
        thumb = new Bounds2(thumb.X - Bounds.X, thumb.Y - Bounds.Y, thumb.Width, thumb.Height);
        if (trackBrush.TryGetColor(out Color trackColor))
        {
            if (enabled && IsPointerOver)
                trackColor = Color.Lerp(trackColor, Color.White, IsHeld ? .16f : .08f);

            if (!context.DrawSkinPart(this, "Track", track, state, trackColor))
                DrawCapsule(context, track, trackBrush, trackColor);
        }
        else
            DrawCapsule(context, track, trackBrush);
        if (IsChecked is null)
            return;

        Brush thumbBrush = enabled ? Thumb : DisabledForeground;

        if (!thumbBrush.TryGetColor(out Color thumbColor) ||
            !context.DrawSkinPart(this, "Thumb", thumb, state, thumbColor))
            DrawCapsule(context, thumb, thumbBrush);
    }

    /// <summary>Draws a rounded track or thumb using horizontal bands.</summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="bounds">The local logical bounds.</param>
    /// <param name="brush">The fill brush.</param>
    /// <param name="color">An optional resolved solid fill color.</param>
    private static void DrawCapsule(ControlDrawContext context, Bounds2 bounds, Brush brush, Color? color = null)
    {
        float radius = bounds.Height / 2;
        const int bands = 32;
        float step = bounds.Height / bands;
        for (int i = 0; i < bands; i++)
        {
            float y = (i + .5f) * step - radius;
            float inset = radius - MathF.Sqrt(MathF.Max(0, radius * radius - y * y));
            var band = new Bounds2(bounds.X + inset, bounds.Y + i * step, bounds.Width - 2 * inset, step);

            if (color is Color solid)
                context.FillRectangle(band, solid);
            else
                context.FillRectangle(band, brush);
        }
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(TrackSize):
                    if (_styleTrackSize.Apply(Converters.Convert<Size2>("Size2", entry.Value)))
                        NotifyPropertyChanged(TrackSizeArgs);
                    break;
                case nameof(ThumbSize):
                    if (_styleThumbSize.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ThumbSizeArgs);
                    break;
                case nameof(TextSpacing):
                    if (_styleTextSpacing.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(TextSpacingArgs);
                    break;
                case nameof(Thumb):
                    if (_styleThumb.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(ThumbArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(TrackSize) => _styleTrackSize.HasLocalValue,
        nameof(ThumbSize) => _styleThumbSize.HasLocalValue,
        nameof(TextSpacing) => _styleTextSpacing.HasLocalValue,
        nameof(Thumb) => _styleThumb.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(TrackSize):
                if (_styleTrackSize.ClearLocal())
                    NotifyPropertyChanged(TrackSizeArgs);
                break;
            case nameof(ThumbSize):
                if (_styleThumbSize.ClearLocal())
                    NotifyPropertyChanged(ThumbSizeArgs);
                break;
            case nameof(TextSpacing):
                if (_styleTextSpacing.ClearLocal())
                    NotifyPropertyChanged(TextSpacingArgs);
                break;
            case nameof(Thumb):
                if (_styleThumb.ClearLocal())
                    NotifyBrushChanged(ThumbArgs);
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
        if (_styleTrackSize.BeginStyle(new Size2(52, 28)))
            NotifyPropertyChanged(TrackSizeArgs);
        if (_styleThumbSize.BeginStyle(24f))
            NotifyPropertyChanged(ThumbSizeArgs);
        if (_styleTextSpacing.BeginStyle(10f))
            NotifyPropertyChanged(TextSpacingArgs);
        if (_styleThumb.BeginStyle(Color.White.ToBrush()))
            NotifyBrushChanged(ThumbArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleTrackSize.CommitStyle())
            NotifyPropertyChanged(TrackSizeArgs);
        if (_styleThumbSize.CommitStyle())
            NotifyPropertyChanged(ThumbSizeArgs);
        if (_styleTextSpacing.CommitStyle())
            NotifyPropertyChanged(TextSpacingArgs);
        if (_styleThumb.CommitStyle())
            NotifyBrushChanged(ThumbArgs);
    }
}

using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays progress without accepting user input.</summary>
public sealed class ProgressBar : RangeControl
{
    private double _phase;
    /// <summary>Creates a passive progress indicator.</summary>
    public ProgressBar() { }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ProgressBar";

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args) { }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        base.OnPropertyChanged(notification);
        InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        ValidateRange();
        return Orientation == Orientation.Horizontal ? new Size2(120, 24) : new Size2(24, 120);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        if (Mode != ProgressBarMode.Indeterminate || !IsAvailable()) return;
        if (!float.IsFinite(AnimationSpeed) || AnimationSpeed < 0) throw new InvalidOperationException("Invalid animation speed.");
        _phase = (_phase + elapsed.TotalSeconds * AnimationSpeed) % 1;
        InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        Bounds2 b = ContentBounds;
        var track = new Bounds2(b.X - Bounds.X, b.Y - Bounds.Y, MathF.Max(0, b.Width), MathF.Max(0, b.Height));
        string state = IsAvailable() ? "Normal" : "Disabled";
        if (!context.DrawSkinPart(this, "Track", track, state)) context.FillRectangle(track, new Color(30, 38, 50));
        float length = Mode == ProgressBarMode.Indeterminate ? .3f : Fraction;
        float offset = Mode == ProgressBarMode.Indeterminate ? (1 - length) * (1 - MathF.Abs(2 * (float)_phase - 1)) : 0;
        Insets2 padding = FillPadding;
        var area = new Bounds2(track.X + padding.Left, track.Y + padding.Top, MathF.Max(0, track.Width - padding.Horizontal), MathF.Max(0, track.Height - padding.Vertical));
        var fill = Orientation == Orientation.Horizontal
            ? new Bounds2(area.X + area.Width * offset, area.Y, area.Width * length, area.Height)
            : new Bounds2(area.X, area.Bottom - area.Height * (offset + length), area.Width, area.Height * length);
        if (fill.Width > 0 && fill.Height > 0 && !context.DrawSkinPart(this, "Fill", fill, state))
            context.FillRectangle(fill, IsAvailable() ? new Color(65, 199, 223) : Color.Gray);
        if (ShowPercentage && Mode == ProgressBarMode.Determinate)
        {
            string text = Fraction.ToString("P0", System.Globalization.CultureInfo.InvariantCulture);
            var font = GetFont(context);
            Size2 size = font.Measure(text);
            context.DrawText(font, text, new Vector2(track.X + (track.Width - size.Width) / 2, track.Y + (track.Height - size.Height) / 2), IsAvailable() ? TextColor : DisabledTextColor);
        }
    }

    private StyleProperty<Insets2> _styleFillPadding = new(Insets2.Zero);
    private static readonly PropertyChangedEventArgs FillPaddingArgs = new(nameof(FillPadding));
    /// <summary>Gets or sets the insets between the track and the progress fill.</summary>
    [StyleProperty(Category = "Layout")]
    public Insets2 FillPadding
    {
        get => _styleFillPadding.Value;
        set { if (_styleFillPadding.SetLocal(value)) NotifyPropertyChanged(FillPaddingArgs); }
    }

    private StyleProperty<ProgressBarMode> _styleMode = new(ProgressBarMode.Determinate);
    private static readonly PropertyChangedEventArgs ModeArgs = new(nameof(Mode));
    /// <summary>Gets or sets the display mode.</summary>
    public ProgressBarMode Mode
    {
        get => _styleMode.Value;
        set { if (_styleMode.SetLocal(value)) NotifyPropertyChanged(ModeArgs); }
    }

    private StyleProperty<bool> _styleShowPercentage = new(false);
    private static readonly PropertyChangedEventArgs ShowPercentageArgs = new(nameof(ShowPercentage));
    /// <summary>Gets or sets the visibility of the percentage label.</summary>
    public bool ShowPercentage
    {
        get => _styleShowPercentage.Value;
        set { if (_styleShowPercentage.SetLocal(value)) NotifyPropertyChanged(ShowPercentageArgs); }
    }

    private StyleProperty<float> _styleAnimationSpeed = new(1f);
    private static readonly PropertyChangedEventArgs AnimationSpeedArgs = new(nameof(AnimationSpeed));
    /// <summary>Gets or sets the animation cycles per second.</summary>
    public float AnimationSpeed
    {
        get => _styleAnimationSpeed.Value;
        set { if (_styleAnimationSpeed.SetLocal(value)) NotifyPropertyChanged(AnimationSpeedArgs); }
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case "FillPadding":
                    if (_styleFillPadding.Apply(Converters.Convert<Insets2>("Insets2", entry.Value))) NotifyPropertyChanged(FillPaddingArgs);
                    break;
                case "Mode":
                    if (_styleMode.Apply(Converters.Convert<ProgressBarMode>("ProgressBarMode", entry.Value))) NotifyPropertyChanged(ModeArgs);
                    break;
                case "ShowPercentage":
                    if (_styleShowPercentage.Apply(Converters.Convert<bool>("Boolean", entry.Value))) NotifyPropertyChanged(ShowPercentageArgs);
                    break;
                case "AnimationSpeed":
                    if (_styleAnimationSpeed.Apply(Converters.Convert<float>("Single", entry.Value))) NotifyPropertyChanged(AnimationSpeedArgs);
                    break;
            }
    }

    internal override bool IsStyleLocal(string property) => property switch
    {
        "FillPadding" => _styleFillPadding.HasLocalValue,
        "Mode" => _styleMode.HasLocalValue,
        "ShowPercentage" => _styleShowPercentage.HasLocalValue,
        "AnimationSpeed" => _styleAnimationSpeed.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case "FillPadding":
                if (_styleFillPadding.ClearLocal()) NotifyPropertyChanged(FillPaddingArgs);
                return;
            case "Mode":
                if (_styleMode.ClearLocal()) NotifyPropertyChanged(ModeArgs);
                return;
            case "ShowPercentage":
                if (_styleShowPercentage.ClearLocal()) NotifyPropertyChanged(ShowPercentageArgs);
                return;
            case "AnimationSpeed":
                if (_styleAnimationSpeed.ClearLocal()) NotifyPropertyChanged(AnimationSpeedArgs);
                return;
            default: base.ResetStyleProperty(property); return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _styleFillPadding.BeginStyle(Insets2.Zero);
        _styleMode.BeginStyle(ProgressBarMode.Determinate);
        _styleShowPercentage.BeginStyle(false);
        _styleAnimationSpeed.BeginStyle(1f);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleFillPadding.CommitStyle()) NotifyPropertyChanged(FillPaddingArgs);
        if (_styleMode.CommitStyle()) NotifyPropertyChanged(ModeArgs);
        if (_styleShowPercentage.CommitStyle()) NotifyPropertyChanged(ShowPercentageArgs);
        if (_styleAnimationSpeed.CommitStyle()) NotifyPropertyChanged(AnimationSpeedArgs);
    }
}

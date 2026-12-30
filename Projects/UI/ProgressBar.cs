using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays progress without accepting user input.</summary>
public sealed partial class ProgressBar : OrientedRangeControl
{
    /// <summary>Identifies changes to NumberFormat.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NumberFormatChangedArgs = new(nameof(NumberFormat));

    /// <summary>Stores the configured NumberFormat value.</summary>
    private string _numberFormat = "P0";

    /// <summary>Identifies changes to CultureName.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CultureNameChangedArgs = new(nameof(CultureName));

    /// <summary>Stores the configured CultureName value.</summary>
    private string _cultureName = string.Empty;

    /// <summary>Identifies changes to AnimationSpeed.</summary>
    private static readonly PropertyChangedEventArgs AnimationSpeedArgs = new(nameof(AnimationSpeed));

    /// <summary>Identifies changes to FillPadding.</summary>
    private static readonly PropertyChangedEventArgs FillPaddingArgs = new(nameof(FillPadding));

    /// <summary>Identifies changes to Mode.</summary>
    private static readonly PropertyChangedEventArgs ModeArgs = new(nameof(Mode));

    /// <summary>Identifies changes to ShowPercentage.</summary>
    private static readonly PropertyChangedEventArgs ShowPercentageArgs = new(nameof(ShowPercentage));

    /// <summary>Stores the styled or locally assigned fill padding.</summary>
    private StyleProperty<Insets2> _styleFillPadding = new(Insets2.Zero);

    /// <summary>Stores the styled or locally assigned mode.</summary>
    private StyleProperty<ProgressBarMode> _styleMode = new(ProgressBarMode.Determinate);

    /// <summary>Stores the styled or locally assigned show percentage.</summary>
    private StyleProperty<bool> _styleShowPercentage = new(false);

    /// <summary>Stores the styled or locally assigned animation speed.</summary>
    private StyleProperty<float> _styleAnimationSpeed = new(1f);

    /// <summary>Stores the normalized animation phase of indeterminate progress.</summary>
    private double _phase;

    /// <summary>Creates a passive progress indicator.</summary>
    public ProgressBar() { }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ProgressBar";

    /// <summary>Gets or sets the insets between the track and the progress fill.</summary>
    [StyleProperty(Category = "Layout")]
    public Insets2 FillPadding
    {
        get => _styleFillPadding.Value;
        set
        {
            if (_styleFillPadding.SetLocal(value))
                NotifyPropertyChanged(FillPaddingArgs);
        }
    }

    /// <summary>Gets or sets whether the indicator displays a known completion fraction or an indeterminate animation.</summary>
    [StyleProperty(Category = "Behavior")]
    public ProgressBarMode Mode
    {
        get => _styleMode.Value;
        set
        {
            if (_styleMode.SetLocal(value))
                NotifyPropertyChanged(ModeArgs);
        }
    }

    /// <summary>Gets or sets whether determinate progress displays a centered percentage label.</summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowPercentage
    {
        get => _styleShowPercentage.Value;
        set
        {
            if (_styleShowPercentage.SetLocal(value))
                NotifyPropertyChanged(ShowPercentageArgs);
        }
    }

    /// <summary>
    /// Gets or sets the culture used for percentage formatting. An empty name selects the invariant culture.
    /// </summary>
    public string CultureName
    {
        get => _cultureName;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.Length != 0) _ = System.Globalization.CultureInfo.GetCultureInfo(value);
            SetNotify(ref _cultureName, value, CultureNameChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the numeric format used for the displayed progress fraction.
    /// </summary>
    public string NumberFormat
    {
        get => _numberFormat;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _ = 0f.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            SetNotify(ref _numberFormat, value, NumberFormatChangedArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative number of indeterminate animation cycles per second; defaults to 1.</summary>
    [StyleProperty(Category = "Behavior", Min = 0, Step = 0.1)]
    public float AnimationSpeed
    {
        get => _styleAnimationSpeed.Value;
        set
        {
            if (_styleAnimationSpeed.SetLocal(value))
                NotifyPropertyChanged(AnimationSpeedArgs);
        }
    }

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
            string text = Fraction.ToString(NumberFormat, CultureName.Length == 0 ? System.Globalization.CultureInfo.InvariantCulture : System.Globalization.CultureInfo.GetCultureInfo(CultureName));
            var font = GetFont(context);
            Size2 size = font.Measure(text);
            context.DrawText(font, text, new Vector2(track.X + (track.Width - size.Width) / 2, track.Y + (track.Height - size.Height) / 2), IsAvailable() ? Foreground : DisabledForeground);
        }
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(FillPadding):
                    if (_styleFillPadding.Apply(Converters.Convert<Insets2>("Insets2", entry.Value))) NotifyPropertyChanged(FillPaddingArgs);
                    break;
                case nameof(Mode):
                    if (_styleMode.Apply(Converters.Convert<ProgressBarMode>("ProgressBarMode", entry.Value))) NotifyPropertyChanged(ModeArgs);
                    break;
                case nameof(ShowPercentage):
                    if (_styleShowPercentage.Apply(Converters.Convert<bool>("Boolean", entry.Value))) NotifyPropertyChanged(ShowPercentageArgs);
                    break;
                case nameof(AnimationSpeed):
                    if (_styleAnimationSpeed.Apply(Converters.Convert<float>("Single", entry.Value))) NotifyPropertyChanged(AnimationSpeedArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(FillPadding) => _styleFillPadding.HasLocalValue,
        nameof(Mode) => _styleMode.HasLocalValue,
        nameof(ShowPercentage) => _styleShowPercentage.HasLocalValue,
        nameof(AnimationSpeed) => _styleAnimationSpeed.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(FillPadding):
                if (_styleFillPadding.ClearLocal()) NotifyPropertyChanged(FillPaddingArgs);
                return;
            case nameof(Mode):
                if (_styleMode.ClearLocal()) NotifyPropertyChanged(ModeArgs);
                return;
            case nameof(ShowPercentage):
                if (_styleShowPercentage.ClearLocal()) NotifyPropertyChanged(ShowPercentageArgs);
                return;
            case nameof(AnimationSpeed):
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

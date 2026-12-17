namespace Sachssoft.Engine.Controls;
/// <summary>
/// A fixed-range or automatically scaled line, step or bar chart for live measurements.
/// </summary>
public partial class Chart : Control
{
    /// <summary>Identifies changes to AutoScale.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs AutoScaleArgs = new(nameof(AutoScale));

    /// <summary>Identifies changes to Kind.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs KindArgs = new(nameof(Kind));

    /// <summary>Identifies changes to LineThickness.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LineThicknessArgs = new(nameof(LineThickness));

    /// <summary>Identifies changes to Maximum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to Minimum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to Series.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SeriesArgs = new(nameof(Series));

    /// <summary>Stores the color associated with each cached geometry buffer.</summary>
    private readonly List<Color> _colors = new();

    /// <summary>Stores the number of active points in each geometry buffer.</summary>
    private readonly List<int> _counts = new();

    /// <summary>Stores cached series geometry.</summary>
    private readonly List<Vector2[]> _points = new();

    /// <summary>Stores kind.</summary>
    private StyleProperty<ChartKind> _Kind = new(ChartKind.Line);

    /// <summary>Stores auto scale.</summary>
    private StyleProperty<bool> _AutoScale = new(true);

    /// <summary>Stores line thickness.</summary>
    private StyleProperty<float> _LineThickness = new(2);

    /// <summary>Stores maximum.</summary>
    private StyleProperty<float> _Maximum = new(100);

    /// <summary>Stores minimum.</summary>
    private StyleProperty<float> _Minimum = new(0);

    /// <summary>Stores dirty.</summary>
    private bool _dirty = true;

    /// <summary>Stores the upper plotted chart bound.</summary>
    private float _high = 1;

    /// <summary>Stores the geometry mode used by the cached samples.</summary>
    private ChartKind _drawKind;

    /// <summary>Stores the line thickness used by the cached samples.</summary>
    private float _drawLineThickness = 2;

    /// <summary>Stores the lower plotted chart bound.</summary>
    private float _low;

    /// <summary>
    /// Creates a chart with an observable series collection.
    /// </summary>
    public Chart()
    {
        Series = new(this, SeriesArgs);
    }

    /// <summary>
    /// Gets the chart series; each has a bounded allocation-free sample buffer.
    /// </summary>
    public ElementCollection<ChartSeries> Series { get; }

    /// <summary>
    /// Gets or sets the geometry mode.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public ChartKind Kind
    {
        get => _Kind.Value;
        set
        {
            if (_Kind.SetLocal(value))
                NotifyPropertyChanged(KindArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Chart";

    /// <summary>
    /// Gets the effective AutoScale value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool AutoScale
    {
        get => _AutoScale.Value;
        set
        {
            if (_AutoScale.SetLocal(value))
                NotifyPropertyChanged(AutoScaleArgs);
        }
    }

    /// <summary>
    /// Gets or sets the lower bound used when automatic scaling is disabled.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Minimum
    {
        get => _Minimum.Value;
        set
        {
            if (_Minimum.SetLocal(value))
                NotifyPropertyChanged(MinimumArgs);
        }
    }

    /// <summary>
    /// Gets or sets the upper bound used when automatic scaling is disabled.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Maximum
    {
        get => _Maximum.Value;
        set
        {
            if (_Maximum.SetLocal(value))
                NotifyPropertyChanged(MaximumArgs);
        }
    }

    /// <summary>
    /// Gets the effective LineThickness value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public float LineThickness
    {
        get => _LineThickness.Value;
        set
        {
            if (_LineThickness.SetLocal(value))
                NotifyPropertyChanged(LineThicknessArgs);
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs args)
    {
        _dirty = true;
        if (args.PropertyName != nameof(Series))
            base.OnPropertyChanged(args);
        else
            InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available) => new(260, 140);

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b)
    {
        _dirty = true;
        Rebuild();
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        Rebuild();
    }

    private void Rebuild()
    {
        if (!_dirty)
            return;
        if (!EnumValid() || !float.IsFinite(LineThickness) || LineThickness <= 0 ||
            !AutoScale && (!float.IsFinite(Minimum) || !float.IsFinite(Maximum) || Maximum <= Minimum))
            throw new InvalidOperationException("Invalid chart range or geometry.");
        _low = Minimum;
        _high = Maximum;
        if (AutoScale)
        {
            _low = 0;
            _high = 0;
            for (int seriesIndex = 0; seriesIndex < Series.Count; seriesIndex++)
            {
                ChartSeries s = Series[seriesIndex];
                for (int i = 0; i < s.Count; i++)
                {
                    _low = MathF.Min(_low, s[i]);
                    _high = MathF.Max(_high, s[i]);
                }
            }

            if (_high <= _low)
                _high = _low + 1;
        }

        while (_points.Count < Series.Count)
        {
            _points.Add(Array.Empty<Vector2>());
            _counts.Add(0);
            _colors.Add(default);
        }

        while (_points.Count > Series.Count)
        {
            int i = _points.Count - 1;
            _points.RemoveAt(i);
            _counts.RemoveAt(i);
            _colors.RemoveAt(i);
        }

        float w = MathF.Max(0, Bounds.Width - Padding.Left - Padding.Right), h = MathF.Max(0, Bounds.Height - Padding.Top - Padding.Bottom);
        for (int s = 0; s < Series.Count; s++)
        {
            var series = Series[s];
            if (_points[s].Length < series.Capacity)
                _points[s] = new Vector2[series.Capacity];
            _counts[s] = series.Count;
            _colors[s] = series.Color;
            for (int i = 0; i < series.Count; i++)
                _points[s][i] = new(Padding.Left + (i + .5f) * w / Math.Max(1, series.Count), Padding.Top + h - (float)Math.Clamp(((double)series[i] - _low) / ((double)_high - _low), -1000000d, 1000000d) * h);
        }

        _drawKind = Kind;
        _drawLineThickness = LineThickness;
        _dirty = false;
    }

    private bool EnumValid() => Kind is ChartKind.Line or ChartKind.Bar or ChartKind.Step;

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        bool skinned = context.DrawSkinPart(this, "Background", LocalBounds);
        if (!skinned)
            context.FillRectangle(LocalBounds, Background);
        float w = MathF.Max(0, Bounds.Width - Padding.Left - Padding.Right), h = MathF.Max(0, Bounds.Height - Padding.Top - Padding.Bottom);
        using (context.PushClipScope(new(Padding.Left, Padding.Top, w, h)))
        {
            for (int j = 0; j <= 4; j++)
            {
                float y = Padding.Top + j * h / 4;
                context.DrawLine(new(Padding.Left, y), new(Padding.Left + w, y), BorderColor);
            }

            float zero = Padding.Top + h - (float)((Math.Clamp(0d, _low, _high) - _low) / ((double)_high - _low)) * h;
            for (int s = 0; s < _points.Count; s++)
            {
                Color color = _colors[s];
                int count = _counts[s];
                for (int i = 0; i < count; i++)
                {
                    Vector2 p = _points[s][i];
                    if (_drawKind == ChartKind.Bar)
                    {
                        float bar = w / Math.Max(1, count) * .8f;
                        context.FillRectangle(new(p.X - bar / 2, MathF.Min(zero, p.Y), bar, MathF.Max(1, MathF.Abs(zero - p.Y))), color);
                    }
                    else if (i > 0)
                    {
                        Vector2 prev = _points[s][i - 1];
                        if (_drawKind == ChartKind.Step)
                        {
                            context.DrawLine(prev, new(p.X, prev.Y), color, _drawLineThickness);
                            context.DrawLine(new(p.X, prev.Y), p, color, _drawLineThickness);
                        }
                        else
                            context.DrawLine(prev, p, color, _drawLineThickness);
                    }
                }
            }
        }

        if (!skinned)
            context.StrokeRectangle(LocalBounds, BorderColor, MathF.Max(1, BorderThickness));
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(Kind):
                    if (_Kind.Apply(Converters.Convert<ChartKind>("ChartKind", entry.Value)))
                        NotifyPropertyChanged(KindArgs);
                    break;
                case nameof(AutoScale):
                    if (_AutoScale.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(AutoScaleArgs);
                    break;
                case nameof(Minimum):
                    if (_Minimum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinimumArgs);
                    break;
                case nameof(Maximum):
                    if (_Maximum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MaximumArgs);
                    break;
                case nameof(LineThickness):
                    if (_LineThickness.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(LineThicknessArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(Kind) => _Kind.HasLocalValue,
        nameof(AutoScale) => _AutoScale.HasLocalValue,
        nameof(Minimum) => _Minimum.HasLocalValue,
        nameof(Maximum) => _Maximum.HasLocalValue,
        nameof(LineThickness) => _LineThickness.HasLocalValue,
        _ => base.IsStyleLocal(property)};

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(Kind):
                if (_Kind.ClearLocal())
                    NotifyPropertyChanged(KindArgs);
                break;
            case nameof(AutoScale):
                if (_AutoScale.ClearLocal())
                    NotifyPropertyChanged(AutoScaleArgs);
                break;
            case nameof(Minimum):
                if (_Minimum.ClearLocal())
                    NotifyPropertyChanged(MinimumArgs);
                break;
            case nameof(Maximum):
                if (_Maximum.ClearLocal())
                    NotifyPropertyChanged(MaximumArgs);
                break;
            case nameof(LineThickness):
                if (_LineThickness.ClearLocal())
                    NotifyPropertyChanged(LineThicknessArgs);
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
        _Kind.BeginStyle(ChartKind.Line);
        _AutoScale.BeginStyle(true);
        _Minimum.BeginStyle(0);
        _Maximum.BeginStyle(100);
        _LineThickness.BeginStyle(2);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_Kind.CommitStyle())
            NotifyPropertyChanged(KindArgs);
        if (_AutoScale.CommitStyle())
            NotifyPropertyChanged(AutoScaleArgs);
        if (_Minimum.CommitStyle())
            NotifyPropertyChanged(MinimumArgs);
        if (_Maximum.CommitStyle())
            NotifyPropertyChanged(MaximumArgs);
        if (_LineThickness.CommitStyle())
            NotifyPropertyChanged(LineThicknessArgs);
    }
}

namespace Sachssoft.Engine.Controls;

public partial class Chart
{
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
    /// Gets the effective Minimum value or assigns a local override.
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
    /// Gets the effective Maximum value or assigns a local override.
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
}

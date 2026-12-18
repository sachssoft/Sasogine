namespace Sachssoft.Engine.Controls;

/// <summary>A shaded interval on the chart value axis.</summary>
public sealed class ChartReferenceBand : Element
{
    /// <summary>Identifies changes to Minimum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to Maximum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to Color.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ColorArgs = new(nameof(Color));

    /// <summary>Stores the lower interval bound.</summary>
    private float _minimum = 0;

    /// <summary>Stores the upper interval bound.</summary>
    private float _maximum = 1;

    /// <summary>Stores the interval fill color.</summary>
    private Color _color = new Color(65, 199, 100, 64);

    /// <summary>Gets or sets the lower interval bound.</summary>
    public float Minimum { get => _minimum; set => SetNotify(ref _minimum, value, MinimumArgs); }

    /// <summary>Gets or sets the upper interval bound.</summary>
    public float Maximum { get => _maximum; set => SetNotify(ref _maximum, value, MaximumArgs); }

    /// <summary>Gets or sets the interval fill color.</summary>
    public Color Color { get => _color; set => SetNotify(ref _color, value, ColorArgs); }
}

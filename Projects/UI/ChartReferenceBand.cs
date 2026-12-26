using Sachssoft.Engine.Controls.Brushes;

namespace Sachssoft.Engine.Controls;

/// <summary>A shaded interval on the chart value axis.</summary>
public sealed class ChartReferenceBand : Element
{
    /// <summary>Identifies changes to Minimum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to Maximum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to Fill.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FillArgs = new(nameof(Fill));

    /// <summary>Stores the lower interval bound.</summary>
    private float _minimum = 0;

    /// <summary>Stores the upper interval bound.</summary>
    private float _maximum = 1;

    /// <summary>Stores the interval fill brush.</summary>
    private Brush _fill = new Color(65, 199, 100, 64).ToBrush();

    /// <summary>Gets or sets the lower interval bound.</summary>
    public float Minimum { get => _minimum; set => SetNotify(ref _minimum, value, MinimumArgs); }

    /// <summary>Gets or sets the upper interval bound.</summary>
    public float Maximum { get => _maximum; set => SetNotify(ref _maximum, value, MaximumArgs); }

    /// <summary>Gets or sets the interval fill brush.</summary>
    public Brush Fill
    {
        get => _fill;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetNotify(ref _fill, value, FillArgs);
        }
    }
}

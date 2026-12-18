namespace Sachssoft.Engine.Controls;

/// <summary>A horizontal reference marker on the chart value axis.</summary>
public sealed class ChartReferenceLine : Element
{
    /// <summary>Identifies changes to Value.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ValueArgs = new(nameof(Value));

    /// <summary>Identifies changes to Color.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ColorArgs = new(nameof(Color));

    /// <summary>Identifies changes to Thickness.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ThicknessArgs = new(nameof(Thickness));

    /// <summary>Identifies changes to Label.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LabelArgs = new(nameof(Label));

    /// <summary>Identifies changes to LineStyle.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LineStyleArgs = new(nameof(LineStyle));

    /// <summary>Stores the reference value.</summary>
    private float _value = 0;

    /// <summary>Stores the marker color.</summary>
    private Color _color = Color.Gray;

    /// <summary>Stores the line thickness in pixels.</summary>
    private float _thickness = 1;

    /// <summary>Stores the optional marker caption.</summary>
    private string _label = "";

    /// <summary>Stores the line pattern.</summary>
    private ChartLineStyle _lineStyle = ChartLineStyle.Solid;

    /// <summary>Gets or sets the reference value.</summary>
    public float Value { get => _value; set => SetNotify(ref _value, value, ValueArgs); }

    /// <summary>Gets or sets the marker color.</summary>
    public Color Color { get => _color; set => SetNotify(ref _color, value, ColorArgs); }

    /// <summary>Gets or sets the line thickness in pixels.</summary>
    public float Thickness { get => _thickness; set => SetNotify(ref _thickness, value, ThicknessArgs); }

    /// <summary>Gets or sets the optional marker caption.</summary>
    public string Label { get => _label; set => SetNotify(ref _label, value, LabelArgs); }

    /// <summary>Gets or sets the line pattern.</summary>
    public ChartLineStyle LineStyle { get => _lineStyle; set => SetNotify(ref _lineStyle, value, LineStyleArgs); }
}

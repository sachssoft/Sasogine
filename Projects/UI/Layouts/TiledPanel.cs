using System;

namespace Sachssoft.Engine.Controls.Layouts;
/// <summary>
/// Arranges children in equal-size tiles, wrapping to the available width.
/// </summary>
public sealed partial class TiledPanel : ContainerControl
{
    /// <summary>Identifies changes to Columns.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ColumnsChangedArgs = new(nameof(Columns));

    /// <summary>Identifies changes to Spacing.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SpacingChangedArgs = new(nameof(Spacing));

    /// <summary>Identifies changes to TileSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TileSizeChangedArgs = new(nameof(TileSize));

    /// <summary>Stores style tile size.</summary>
    private StyleProperty<Size2> _styleTileSize = new(new Size2(120, 80));

    /// <summary>Stores style spacing.</summary>
    private StyleProperty<float> _styleSpacing = new(8f);

    /// <summary>Stores style columns.</summary>
    private StyleProperty<int> _styleColumns = new(0);

    /// <summary>
    /// Initializes a new tiled panel instance.
    /// </summary>
    public TiledPanel() : base()
    {
    }

    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>
    /// Gets or sets tile size.
    /// </summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Size2 TileSize { get => ConfigTileSize; set => ConfigTileSize = value; }

    /// <summary>
    /// Gets or sets spacing.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Spacing { get => ConfigSpacing; set => ConfigSpacing = value; }

    /// <summary>
    /// Gets or sets the configured column count. Zero automatically fits tiles to the available width.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1)]
    public int Columns { get => ConfigColumns; set => ConfigColumns = value; }

    internal float ConfigSpacing
    {
        get => _styleSpacing.Value;
        set
        {
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }

    internal Size2 ConfigTileSize
    {
        get => _styleTileSize.Value;
        set
        {
            if (_styleTileSize.SetLocal(value))
                NotifyPropertyChanged(TileSizeChangedArgs);
        }
    }

    internal int ConfigColumns
    {
        get => _styleColumns.Value;
        set
        {
            if (_styleColumns.SetLocal(value))
                NotifyPropertyChanged(ColumnsChangedArgs);
        }
    }

    private int CountColumns(float width)
    {
        ValidateSize(TileSize, false);
        if (TileSize.Width <= 0 || TileSize.Height <= 0 || !float.IsFinite(Spacing) || Spacing < 0 || Columns < 0)
            throw new InvalidOperationException("Invalid tile layout.");
        return CalculateColumns(width, TileSize.Width, Spacing, Columns, Children.Count);
    }

    internal static int CalculateColumns(float width, float tileWidth, float spacing, int columns, int count) =>
        columns > 0 ? columns : float.IsFinite(width) ? Math.Max(1, (int)Math.Min(int.MaxValue, Math.Floor(((double)width + spacing) / (tileWidth + (double)spacing)))) : Math.Max(1, count);

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        int columns = CountColumns(available.Width), count = 0;
        foreach (Control child in Children)
        {
            child.Measure(context, TileSize);
            if (child.IsVisible)
                count++;
        }

        if (count == 0)
            return Size2.Zero;
        int rows = (count - 1) / columns + 1;
        return new Size2(CalculateExtent(Math.Min(columns, count), TileSize.Width), CalculateExtent(rows, TileSize.Height));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 contentBounds)
    {
        int columns = CountColumns(contentBounds.Width), index = 0;
        foreach (Control child in Children)
        {
            if (!child.IsVisible)
            {
                child.Arrange(Bounds2.Zero);
                continue;
            }
            float x = contentBounds.X + (float)(index % columns * ((double)TileSize.Width + Spacing));
            float y = contentBounds.Y + (float)(index / columns * ((double)TileSize.Height + Spacing));
            child.Arrange(new Bounds2(x, y, TileSize.Width, TileSize.Height), true);
            index++;
        }
    }

    /// <summary>Calculates a finite extent without adding a trailing gap.</summary>
    /// <param name="count">The number of occupied slots.</param>
    /// <param name="size">The logical size along the layout axis.</param>
    /// <returns>The total occupied extent.</returns>
    private float CalculateExtent(int count, float size)
    {
        double extent = count == 0 ? 0 : count * (double)size + (count - 1d) * Spacing;
        if (extent > float.MaxValue)
            throw new InvalidOperationException("The tile layout exceeds the supported coordinate range.");
        return (float)extent;
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(Spacing):
                    if (_styleSpacing.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(SpacingChangedArgs);
                    break;
                case nameof(TileSize):
                    if (_styleTileSize.Apply(Converters.Convert<Size2>("Size2", entry.Value)))
                        NotifyPropertyChanged(TileSizeChangedArgs);
                    break;
                case nameof(Columns):
                    if (_styleColumns.Apply(Converters.Convert<int>("Int32", entry.Value)))
                        NotifyPropertyChanged(ColumnsChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(Spacing):
                return _styleSpacing.HasLocalValue;
            case nameof(TileSize):
                return _styleTileSize.HasLocalValue;
            case nameof(Columns):
                return _styleColumns.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(Spacing):
                if (_styleSpacing.ClearLocal())
                    NotifyPropertyChanged(SpacingChangedArgs);
                return;
            case nameof(TileSize):
                if (_styleTileSize.ClearLocal())
                    NotifyPropertyChanged(TileSizeChangedArgs);
                return;
            case nameof(Columns):
                if (_styleColumns.ClearLocal())
                    NotifyPropertyChanged(ColumnsChangedArgs);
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
        if (_styleSpacing.BeginStyle(8f))
            NotifyPropertyChanged(SpacingChangedArgs);
        if (_styleTileSize.BeginStyle(new Size2(120, 80)))
            NotifyPropertyChanged(TileSizeChangedArgs);
        if (_styleColumns.BeginStyle(0))
            NotifyPropertyChanged(ColumnsChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleSpacing.CommitStyle())
            NotifyPropertyChanged(SpacingChangedArgs);
        if (_styleTileSize.CommitStyle())
            NotifyPropertyChanged(TileSizeChangedArgs);
        if (_styleColumns.CommitStyle())
            NotifyPropertyChanged(ColumnsChangedArgs);
    }
}

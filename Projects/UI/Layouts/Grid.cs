using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls.Layouts;
/// <summary>
/// Two-dimensional automatic, fixed and proportional layout with limits, margins and row/column spans.
/// </summary>
public partial class Grid : ContainerControl
{
    /// <summary>Identifies changes to Columns.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ColumnsChangedArgs = new(nameof(Columns));

    /// <summary>Identifies changes to Rows.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs RowsChangedArgs = new(nameof(Rows));

    /// <summary>Identifies changes to ShowGridLines.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ShowGridLinesChangedArgs = new(nameof(ShowGridLines));

    /// <summary>Identifies changes to Spacing.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SpacingChangedArgs = new(nameof(Spacing));

    /// <summary>Caches the row-axis layout.</summary>
    private readonly GridAxisLayout _rows = new();

    /// <summary>Caches the column-axis layout.</summary>
    private readonly GridAxisLayout _columns = new();

    /// <summary>Stores columns collection.</summary>
    private ElementCollection<GridColumn>? _columnsCollection;

    /// <summary>Stores rows collection.</summary>
    private ElementCollection<GridRow>? _rowsCollection;

    /// <summary>Stores style spacing.</summary>
    private StyleProperty<float> _styleSpacing = new(0f);

    /// <summary>Stores show grid lines.</summary>
    private bool _showGridLines;

    /// <summary>
    /// Creates a grid.
    /// </summary>
    public Grid()
    {
        Cells = new CellCollection(this);
    }

    /// <summary>
    /// Gets the rows. An empty collection provides one proportional row.
    /// </summary>
    public IList<GridRow> Rows => _rowsCollection ??= new(this, RowsChangedArgs);

    /// <summary>
    /// Gets the columns. An empty collection provides one proportional column.
    /// </summary>
    public IList<GridColumn> Columns => _columnsCollection ??= new(this, ColumnsChangedArgs);

    /// <summary>
    /// Gets placement metadata, separate from child ownership.
    /// </summary>
    public CellCollection Cells { get; }

    /// <summary>
    /// Gets or sets the gap between adjacent rows and columns.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Spacing
    {
        get => _styleSpacing.Value;
        set
        {
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>
    /// Gets or sets whether row and column boundaries are drawn.
    /// </summary>
    public  bool ShowGridLines
    {
        get => _showGridLines;
        set => SetNotify(ref _showGridLines, value, ShowGridLinesChangedArgs);
    }

    /// <inheritdoc/>
    public override void Remove(Control child)
    {
        base.Remove(child);
        Cells.Remove(child);
    }

    /// <inheritdoc/>
    public override void Clear()
    {
        base.Clear();
        Cells.Clear();
    }

    /// <summary>
    /// Gets the last arranged row height.
    /// </summary>
    public float GetRowHeight(int row) => _rows.Sizes[row];

    /// <summary>
    /// Gets the last arranged column width.
    /// </summary>
    public float GetColumnWidth(int column) => _columns.Sizes[column];

    private GridCell GetCell(Control child)
    {
        GridCell cell = Cells.TryGetValue(child, out var placement) ? placement : new(0, 0, 1, 1);
        if (cell.Row >= _rows.Count || cell.Column >= _columns.Count || cell.RowSpan > _rows.Count - cell.Row || cell.ColumnSpan > _columns.Count - cell.Column)
            throw new InvalidOperationException("Grid cell is outside its rows or columns.");
        return cell;
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        float gap = Spacing;
        if (!float.IsFinite(gap) || gap < 0)
            throw new InvalidOperationException("Invalid grid spacing.");
        _rows.Configure(Rows);
        _columns.Configure(Columns);
        for (int pass = 0; pass < 3; pass++)
        {
            _columns.ResolveProportions(available.Width, gap);
            _rows.ResolveProportions(available.Height, gap);
            foreach (Control child in Children)
            {
                GridCell cell = GetCell(child);
                float width = _columns.NeedsNaturalMeasure(cell.Column, cell.ColumnSpan, !float.IsFinite(available.Width)) ? float.PositiveInfinity : _columns.Span(cell.Column, cell.ColumnSpan, gap);
                float height = _rows.NeedsNaturalMeasure(cell.Row, cell.RowSpan, !float.IsFinite(available.Height)) ? float.PositiveInfinity : _rows.Span(cell.Row, cell.RowSpan, gap);
                child.Measure(context, new Size2(width, height));
                _columns.Grow(cell.Column, cell.ColumnSpan, child.DesiredSize.Width, gap, !float.IsFinite(available.Width));
                _rows.Grow(cell.Row, cell.RowSpan, child.DesiredSize.Height, gap, !float.IsFinite(available.Height));
            }
        }

        _columns.ResolveProportions(available.Width, gap);
        _rows.ResolveProportions(available.Height, gap);
        return new Size2(_columns.Total(gap), _rows.Total(gap));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        float gap = Spacing;
        _columns.ResolveProportions(bounds.Width, gap);
        _rows.ResolveProportions(bounds.Height, gap);
        foreach (Control child in Children)
        {
            GridCell cell = GetCell(child);
            child.Arrange(new Bounds2(bounds.X + _columns.Offset(cell.Column, gap), bounds.Y + _rows.Offset(cell.Row, gap), _columns.Span(cell.Column, cell.ColumnSpan, gap), _rows.Span(cell.Row, cell.RowSpan, gap)), true);
        }
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        if (!ShowGridLines)
            return;
        float gap = Spacing;
        for (int r = 1; r < _rows.Count; r++)
            context.FillRectangle(new Bounds2(Padding.Left, Padding.Top + _rows.Offset(r, gap) - gap / 2, ContentBounds.Width, 1), BorderColor);
        for (int c = 1; c < _columns.Count; c++)
            context.FillRectangle(new Bounds2(Padding.Left + _columns.Offset(c, gap) - gap / 2, Padding.Top, 1, ContentBounds.Height), BorderColor);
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
            }
        }
    }

    /// <summary>
    /// Places a control in the grid at the specified column and row,
    /// optionally spanning multiple columns and rows. An existing child is repositioned without duplication.
    /// </summary>
    /// <param name="control">The control to place in the grid.</param>
    /// <param name="column">The zero-based column index.</param>
    /// <param name="row">The zero-based row index.</param>
    /// <param name="columnSpan">The number of columns occupied by the control.</param>
    /// <param name="rowSpan">The number of rows occupied by the control.</param>
    public void Place(
        Control control,
        int column = 0,
        int row = 0,
        int columnSpan = 1,
        int rowSpan = 1)
    {
        Cells.Put(control, row: row, column: column, columnSpan: columnSpan, rowSpan: rowSpan);
        if (!ReferenceEquals(control.Parent, this))
            Children.Add(control);
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(Spacing):
                return _styleSpacing.HasLocalValue;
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
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        if (_styleSpacing.BeginStyle(0f))
            NotifyPropertyChanged(SpacingChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleSpacing.CommitStyle())
            NotifyPropertyChanged(SpacingChangedArgs);
    }
}

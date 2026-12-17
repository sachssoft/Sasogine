using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls.Layouts;

public partial class Grid
{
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
    [StyleProperty(Category = "Layout")]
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
}

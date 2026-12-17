using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Sachssoft.Engine.Controls;

public partial class DataTable
{
    /// <summary>Gets or sets the observable data source for the table rows.</summary>
    public System.Collections.IEnumerable? ItemsSource
    {
        get => _dataRows?.Source;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataRows?.Source, value))
                return;
            var projection = _dataRows ??= new ItemsProjection<object>(InvalidateMeasure);
            projection.SetSource(value, Items.Count != 0);
            if (Workspace is not null)
                projection.Attach();
            NotifyPropertyChanged(ItemsSourceChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets whether Ctrl/Shift and Ctrl+A select multiple full rows.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool MultiSelect { get => ConfigMultiSelect; set => ConfigMultiSelect = value; }

    /// <summary>
    /// Gets selected source row indices in source order.
    /// </summary>
    public IReadOnlyList<int> SelectedIndices => Array.AsReadOnly(_selectedRows.ToArray());

    /// <summary>
    /// Gets selected source objects in source order.
    /// </summary>
    public IReadOnlyList<object> SelectedItems => Array.AsReadOnly(_selectedRows.Where(i => i >= 0 && i < Items.Count).Select(i => Items[i]).ToArray());

    /// <summary>
    /// Gets source rows.
    /// </summary>
    public IList<object> Items => _dataRows?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<object>(ConfigItems)
        : ConfigItems;

    /// <summary>
    /// Gets explicit column propertiess.
    /// </summary>
    public IList<DataTableColumn> Columns => ConfigColumnDefinitions;

    /// <summary>
    /// Gets the independent horizontal scrollbar.
    /// </summary>
    public ScrollBar HorizontalScrollBar { get; }

    /// <summary>
    /// Gets the independent vertical scrollbar.
    /// </summary>
    public ScrollBar VerticalScrollBar { get; }

    /// <summary>
    /// Gets visible row viewport bounds.
    /// </summary>
    public Bounds2 ViewportBounds => _body;

    /// <summary>
    /// Gets or sets source row selection; sorting does not change source indices.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get => ConfigSelectedIndex >= 0 && ConfigSelectedIndex < Items.Count ? ConfigSelectedIndex : -1;
        set
        {
            if (value < -1 || value >= Items.Count)
                throw new ArgumentOutOfRangeException(nameof(value));
            _anchor = value;
            SetRows(value >= 0 ? new[] { value } : Array.Empty<int>(), value);
        }
    }

    /// <summary>
    /// Gets the selected source item.
    /// </summary>
    public object? SelectedItem => SelectedIndex < 0 ? null : Items[SelectedIndex];

    /// <summary>
    /// Gets the current sort column.
    /// </summary>
    public DataTableColumn? SortColumn => _sortColumn;

    /// <summary>
    /// Gets the current sorting direction, or <see langword="null"/> for source order.
    /// </summary>
    public Sachssoft.Engine.SortDirection? SortDirection => _direction;

    /// <summary>
    /// Gets whether an inline editor is active.
    /// </summary>
    public bool IsEditing => _editRow >= 0;

    /// <summary>
    /// Gets the inline editor for validation and customization.
    /// </summary>
    public TextBox CellEditor => _editor;

    /// <summary>
    /// Gets the last expected conversion/validation error.
    /// </summary>
    public string EditError { get; private set; } = string.Empty;

    /// <summary>
    /// Gets or sets the command executed by Enter or double-click. Null parameter defaults to the selected row.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public System.Windows.Input.ICommand? Command { get => ConfigCommand; set => ConfigCommand = value; }

    /// <summary>
    /// Gets or sets an explicit row activation parameter.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public  object? CommandParameter
    {
        get => ConfigCommandParameter;
        set => ConfigCommandParameter = value;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "DataTable";

    private float RowHeight
    {
        get
        {
            _rowHeight.EnsureChange(ConfigItemHeight);
            float value = _rowHeight.NewValue;
            if (!float.IsFinite(value) || value <= 0)
                throw new InvalidOperationException("Invalid table row height.");
            return value;
        }
    }

    /// <summary>Gets the effective visible header height, or zero when headers are hidden.</summary>
    private float EffectiveHeaderHeight
    {
        get
        {
            _headerHeight.EnsureChange(ConfigHeaderHeight);
            float value = _headerHeight.NewValue;
            if (!float.IsFinite(value) || value < 0)
                throw new InvalidOperationException("Invalid table header height.");
            return ConfigShowHeaders ? value : 0;
        }
    }

    internal float ConfigScrollBarThickness
    {
        get => _styleScrollBarThickness.Value;
        set
        {
            if (_styleScrollBarThickness.SetLocal(value))
                NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets ScrollBarThickness; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public  float ScrollBarThickness
    {
        get => ConfigScrollBarThickness;
        set => ConfigScrollBarThickness = value;
    }

    internal float ConfigItemHeight
    {
        get => _styleItemHeight.Value;
        set
        {
            if (_styleItemHeight.SetLocal(value))
                NotifyPropertyChanged(ItemHeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets ItemHeight; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public float ItemHeight { get => ConfigItemHeight; set => ConfigItemHeight = value; }

    internal bool ConfigMultiSelect
    {
        get => _styleMultiSelect.Value;
        set
        {
            if (_styleMultiSelect.SetLocal(value))
                NotifyPropertyChanged(MultiSelectChangedArgs);
        }
    }

    internal int ConfigSelectedIndex
    {
        get => _styleSelectedIndex.Value;
        set
        {
            if (_styleSelectedIndex.SetLocal(value))
                NotifyPropertyChanged(SelectedIndexChangedArgs);
        }
    }

    internal System.Windows.Input.ICommand? ConfigCommand
    {
        get => _styleCommand.Value;
        set
        {
            if (_styleCommand.SetLocal(value))
                NotifyPropertyChanged(CommandChangedArgs);
        }
    }

    internal object? ConfigCommandParameter
    {
        get => _styleCommandParameter.Value;
        set
        {
            if (_styleCommandParameter.SetLocal(value))
                NotifyPropertyChanged(CommandParameterChangedArgs);
        }
    }

    /// <summary>Gets or sets the configured table header height in logical pixels, independently of header visibility.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float HeaderHeight
    {
        get => ConfigHeaderHeight;
        set => ConfigHeaderHeight = value;
    }

    /// <summary>Gets or sets the local or styled header height.</summary>
    internal float ConfigHeaderHeight
    {
        get => _styleHeaderHeight.Value;
        set
        {
            if (_styleHeaderHeight.SetLocal(value))
                NotifyPropertyChanged(HeaderHeightChangedArgs);
        }
    }

    internal IList<object> ConfigItems => _ownedItems ??= new(this, ItemsCollectionArgs);

    internal IList<object> ConfigRows => ConfigItems;

    /// <summary>
    /// Gets the owned collection for Rows.
    /// </summary>
    public IList<object> Rows { get => Items; }

    internal IList<DataTableColumn> ConfigColumnDefinitions => _ownedColumnDefinitions ??= new(this, ColumnDefinitionsCollectionArgs);

    /// <summary>
    /// Gets the owned collection for Tracks.
    /// </summary>
    public IList<DataTableColumn> Tracks { get => ConfigColumnDefinitions; }

    internal  bool ConfigShowHeaders
    {
        get => _storedShowHeaders;
        set => SetNotify(ref _storedShowHeaders, value, ShowHeadersStorageArgs);
    }

    /// <summary>
    /// Gets or sets the value for ShowHeaders.
    /// </summary>
    public bool ShowHeaders { get => ConfigShowHeaders; set => ConfigShowHeaders = value; }

    internal  bool ConfigCanUserResizeColumns
    {
        get => _storedCanUserResizeColumns;
        set => SetNotify(ref _storedCanUserResizeColumns, value, CanUserResizeColumnsStorageArgs);
    }

    /// <summary>
    /// Gets or sets the value for CanUserResizeColumns.
    /// </summary>
    public  bool CanUserResizeColumns
    {
        get => ConfigCanUserResizeColumns;
        set => ConfigCanUserResizeColumns = value;
    }

    internal  bool ConfigCanUserSortColumns
    {
        get => _storedCanUserSortColumns;
        set => SetNotify(ref _storedCanUserSortColumns, value, CanUserSortColumnsStorageArgs);
    }

    /// <summary>
    /// Gets or sets the value for CanUserSortColumns.
    /// </summary>
    public  bool CanUserSortColumns
    {
        get => ConfigCanUserSortColumns;
        set => ConfigCanUserSortColumns = value;
    }

    internal  bool ConfigShowGridLines
    {
        get => _storedShowGridLines;
        set => SetNotify(ref _storedShowGridLines, value, ShowGridLinesStorageArgs);
    }

    /// <summary>
    /// Gets or sets the value for ShowGridLines.
    /// </summary>
    public bool ShowGridLines { get => ConfigShowGridLines; set => ConfigShowGridLines = value; }
}

using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class ToolBox
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "ToolBox";

    /// <summary>
    /// Gets or sets the fixed column count; zero allows Rows or automatic width-based wrapping.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public int Columns
    {
        get => _columns.Value;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_columns.SetLocal(value))
                NotifyPropertyChanged(ColumnsChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the fixed row count when Columns is zero; zero enables automatic wrapping.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public int Rows
    {
        get => _rows.Value;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_rows.SetLocal(value))
                NotifyPropertyChanged(RowsChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the gap between adjacent cells.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public float Spacing
    {
        get => _spacing.Value;
        set
        {
            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_spacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }
}

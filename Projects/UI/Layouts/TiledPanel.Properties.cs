using System;

namespace Sachssoft.Engine.Controls.Layouts;

public sealed partial class TiledPanel
{
    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>
    /// Gets or sets tile size.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Size2 TileSize { get => ConfigTileSize; set => ConfigTileSize = value; }

    /// <summary>
    /// Gets or sets spacing.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public float Spacing { get => ConfigSpacing; set => ConfigSpacing = value; }

    /// <summary>
    /// Gets or sets columns.
    /// </summary>
    [StyleProperty(Category = "Layout")]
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
}

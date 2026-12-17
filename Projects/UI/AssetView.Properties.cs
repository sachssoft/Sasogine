using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class AssetView
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "AssetView";

    /// <summary>
    /// Gets or sets the metadata snapshot. Call Refresh after changing an existing source collection.
    /// </summary>
    public IReadOnlyList<AssetItem> Source
    {
        get => _source;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetNotify(ref _source, value, SourceArgs))
                Refresh();
        }
    }

    /// <summary>
    /// Gets or sets a case-insensitive name, identifier or kind filter.
    /// </summary>
    public string FilterText
    {
        get => _filterText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetNotify(ref _filterText, value, FilterTextArgs))
                Refresh();
        }
    }

    /// <summary>
    /// Gets or sets an optional application or reference-type predicate.
    /// </summary>
    public Predicate<AssetItem>? Filter
    {
        get => _filter;
        set
        {
            if (SetNotify(ref _filter, value, FilterArgs))
                Refresh();
        }
    }

    /// <summary>
    /// Gets the primary selected asset.
    /// </summary>
    public AssetItem? SelectedAsset => SelectedItem?.Value as AssetItem;

    /// <inheritdoc/>
    protected override float ItemSpacing => ViewMode == AssetViewMode.Tiles ? Spacing : 0;

    /// <inheritdoc/>
    protected override float ItemExtent => ViewMode == AssetViewMode.Tiles ? TileSize.Height : MathF.Max(40, ItemHeight);

    /// <summary>
    /// Gets or sets the TileSize; a local assignment overrides the central style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Size2 TileSize
    {
        get => _tileSize.Value;
        set
        {
            if (_tileSize.SetLocal(value))
                NotifyPropertyChanged(TileSizeArgs);
        }
    }

    /// <summary>
    /// Gets or sets the Spacing; a local assignment overrides the central style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public float Spacing
    {
        get => _spacing.Value;
        set
        {
            if (_spacing.SetLocal(value))
                NotifyPropertyChanged(SpacingArgs);
        }
    }

    /// <summary>
    /// Gets or sets the ViewMode; a local assignment overrides the central style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public AssetViewMode ViewMode
    {
        get => _viewMode.Value;
        set
        {
            if (_viewMode.SetLocal(value))
                NotifyPropertyChanged(ViewModeArgs);
        }
    }
}

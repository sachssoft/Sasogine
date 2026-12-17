using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using System;
using System.Collections.Generic;
using TabPlacement = Sachssoft.Engine.Placement;

namespace Sachssoft.Engine.Controls;

public partial class TabControl
{
    /// <summary>Gets the lazily initialized source projection.</summary>
    private ItemsProjection<TabItem> Projection => _dataItems ??= new ItemsProjection<TabItem>(InvalidateMeasure);

    /// <summary>Gets or sets the observable data source for the displayed items.</summary>
    public System.Collections.IEnumerable? ItemsSource
    {
        get => _dataItems?.Source;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataItems?.Source, value))
                return;
            Projection.SetSource(value, Items.Count != 0);
            if (Workspace is not null)
                Projection.Attach();
            CollectionChanged(DataItemsSourceChangedArgs);
        }
    }

    /// <summary>Gets or sets the factory used to present an entry from the data source.</summary>
    public ITemplate<object?, Control>? ContentTemplate
    {
        get => _dataTemplate;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataTemplate, value))
                return;
            _dataTemplate = value;
            Projection.Refresh(recreate: true);
        }
    }

    /// <summary>Gets or sets the presentation of each data-driven tab header.</summary>
    public ITemplate<object?, Control>? HeaderTemplate
    {
        get => _headerTemplate;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_headerTemplate, value))
                return;
            _headerTemplate = value;
            Projection.Refresh(recreate: true);
        }
    }

    /// <summary>
    /// Gets the retained pages.
    /// </summary>
    public IList<TabItem> Items => _dataItems?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<TabItem>(ConfigItems)
        : ConfigItems;

    /// <summary>
    /// Gets or sets the selected source index; -1 leaves the content empty.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get => ResolveSelectedIndex(ConfigSelectedIndex);
        set
        {
            if (value < -1 || value >= Items.Count)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (value >= 0 && !Items[value].IsEnabled)
                return;
            ConfigSelectedIndex = value;
        }
    }

    /// <summary>
    /// Gets the selected page.
    /// </summary>
    public TabItem? SelectedItem => SelectedIndex < 0 ? null : Items[SelectedIndex];

    /// <summary>
    /// Gets the independent header scroll viewer.
    /// </summary>
    public ScrollViewer HeaderScrollViewer => _headerView;

    /// <summary>Gets or sets whether visible header buttons share the available strip length equally. Defaults to false.</summary>
    /// <remarks>Top and Bottom share width; Left and Right share height. False preserves natural sizing and overflow scrolling.
    /// Stretched captions are clipped when necessary. Unbounded measurement remains natural until a finite arrangement is available.</remarks>
    [StyleProperty(Category = "Layout")]
    public bool StretchHeaders
    {
        get => _styleStretchHeaders.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleStretchHeaders.SetLocal(value))
                NotifyPropertyChanged(StretchHeadersChangedArgs);
        }
    }

    /// <summary>Gets or sets the edge containing the header strip. The default is Top; changing it preserves the selected page.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The value is not a supported edge.</exception>
    [StyleProperty(Category = "Layout")]
    public TabPlacement TabStripPlacement
    {
        get => _styleTabStripPlacement.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not (TabPlacement.Top or TabPlacement.Left or TabPlacement.Bottom or TabPlacement.Right))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleTabStripPlacement.SetLocal(value))
                NotifyPropertyChanged(TabStripPlacementArgs);
        }
    }

    /// <summary>Gets or sets the logical header width for Left and Right placement, excluding the scrollbar. Defaults to 160.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The width is not finite or is less than one.</exception>
    [StyleProperty(Category = "Layout", Min = 1, Step = 1, Unit = "px")]
    public float HeaderWidth
    {
        get => _styleHeaderWidth.Value;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value) || value < 1)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleHeaderWidth.SetLocal(value))
                NotifyPropertyChanged(HeaderWidthArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(TabControl);

    /// <summary>Gets whether the strip uses its vertical axis for header placement.</summary>
    private bool VerticalHeaders => TabStripPlacement is TabPlacement.Left or TabPlacement.Right;

    /// <summary>Gets or sets the effective natural-layout scrollbar thickness.</summary>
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
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ScrollBarThickness
    {
        get => ConfigScrollBarThickness;
        set => ConfigScrollBarThickness = value;
    }

    /// <summary>Gets or sets the selected source index using the existing style storage.</summary>
    internal int ConfigSelectedIndex
    {
        get => _styleSelectedIndex.Value;
        set
        {
            if (_styleSelectedIndex.SetLocal(value))
                NotifyPropertyChanged(SelectedIndexChangedArgs);
        }
    }

    /// <summary>Gets or sets the natural header and horizontal-strip height.</summary>
    internal float ConfigHeaderHeight
    {
        get => _styleHeaderHeight.Value;
        set
        {
            if (_styleHeaderHeight.SetLocal(value))
                NotifyPropertyChanged(HeaderHeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the horizontal strip and natural side-header height. StretchHeaders overrides individual side-header heights.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 1, Step = 1, Unit = "px")]
    public float HeaderHeight
    {
        get => ConfigHeaderHeight;
        set => ConfigHeaderHeight = value;
    }

    /// <summary>Gets the lazily created ownership-aware page collection.</summary>
    internal IList<TabItem> ConfigItems => _ownedItems ??= new(this);
}

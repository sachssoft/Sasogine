using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace Sachssoft.Engine.Controls;

public partial class ListBox
{
    /// <summary>Gets the lazily initialized source projection.</summary>
    private ItemsProjection<SelectorItem> DataItems => _dataItems ??= new ItemsProjection<SelectorItem>(InvalidateMeasure);

    /// <summary>Gets or sets the observable source of selectable entries.</summary>
    public System.Collections.IEnumerable? ItemsSource
    {
        get => _dataItems?.Source;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataItems?.Source, value))
                return;
            DataItems.SetSource(value, Items.Count != 0);
            if (Workspace is not null)
                DataItems.Attach();
            OnItemPresentationChanged();
            NotifyPropertyChanged(ItemsSourceArgs);
        }
    }

    /// <summary>Gets or sets the optional caption selector for data items.</summary>
    public Func<object?, string>? ItemTextSelector
    {
        get => _itemTextSelector;
        set
        {
            if (ReferenceEquals(_itemTextSelector, value))
                return;
            _itemTextSelector = value;
            DataItems.Refresh(recreate: true);
            OnItemPresentationChanged();
        }
    }

    /// <summary>Gets or sets the reusable control template for data items.</summary>
    public IRecyclingItemTemplate? ItemTemplate
    {
        get => _itemTemplate;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_itemTemplate, value))
                return;
            _itemTemplate = value;
            OnItemPresentationChanged();
        }
    }

    /// <summary>Gets or sets the panel factory for templated items.</summary>
    public ITemplate<ItemsControl, ContainerControl>? ItemsPanel
    {
        get => _itemsPanel;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_itemsPanel, value))
                return;
            _itemsPanel = value;
            OnItemPresentationChanged();
        }
    }

    /// <summary>Gets or sets the primary selection by its application data.</summary>
    public object? SelectedValue
    {
        get => _hasPendingSelectedValue ? _pendingSelectedValue : SelectedItem?.Value;
        set
        {
            if (_dataItems is { NeedsSynchronization: true })
            {
                _pendingSelectedValue = value;
                _hasPendingSelectedValue = true;
                return;
            }
            int index = -1;
            if (value is not null)
                for (int i = 0; i < Items.Count; i++)
                    if (ReferenceEquals(Items[i].Value, value) || Equals(Items[i].Value, value))
                    {
                        index = i;
                        break;
                    }
            SelectedIndex = index;
        }
    }

    /// <summary>Gets the shared items host when the list uses a template or custom panel.</summary>
    public ItemsControl? ItemsPresenter => _itemsPresenter;

    /// <summary>Gets the viewport used for the templated list, when active.</summary>
    public ScrollViewer? ItemsViewport => ItemsPresenter?.ItemsScrollViewer ?? _templateHost as ScrollViewer;

    /// <summary>
    /// Gets the arranged item viewport in workspace coordinates.
    /// </summary>
    protected Bounds2 ItemViewport => _viewport;

    /// <summary>
    /// Gets the arranged number of item columns.
    /// </summary>
    protected int ItemColumns => _columns;

    /// <summary>
    /// Gets the spacing between rows and columns.
    /// </summary>
    protected virtual float ItemSpacing => 0;

    /// <summary>
    /// Gets the effective item height.
    /// </summary>
    protected virtual float ItemExtent => ItemHeight;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ListBox";

    /// <summary>
    /// Gets the observable collection of selectable items.
    /// </summary>
    public IList<SelectorItem> Items => _dataItems?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<SelectorItem>(ConfigItems)
        : ConfigItems;

    /// <summary>
    /// Gets the independent vertical scrollbar.
    /// </summary>
    public ScrollBar ScrollBar => ItemsViewport?.VerticalScrollBar ?? _legacyScrollBar;

    /// <summary>Gets or sets whether fingers can scroll the list vertically. Defaults to true; mouse and keyboard behavior is preserved.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsSwipeEnabled
    {
        get => _styleIsSwipeEnabled.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsSwipeEnabled.SetLocal(value))
                NotifyPropertyChanged(IsSwipeEnabledArgs);
        }
    }

    /// <summary>Gets whether a finger currently owns an active scroll gesture.</summary>
    public bool IsSwiping => ItemsViewport?.IsSwiping ?? _isSwiping;

    /// <summary>Gets or sets the positive touch movement threshold in logical UI units. Defaults to 12.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The threshold is nonfinite or not positive.</exception>
    [StyleProperty(Category = "Interaction", Step = 1, Unit = "px")]
    public float SwipeThreshold
    {
        get => _styleSwipeThreshold.Value;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleSwipeThreshold.SetLocal(value))
                NotifyPropertyChanged(SwipeThresholdArgs);
        }
    }

    /// <summary>
    /// Gets or sets the logical height of each item row.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ItemHeight
    {
        get => ConfigItemHeight;
        set => ConfigItemHeight = value;
    }

    /// <summary>
    /// Gets or sets whether range and additive selection are enabled.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool MultiSelect
    {
        get => ConfigMultiSelect;
        set => ConfigMultiSelect = value;
    }

    /// <summary>
    /// Gets or sets the primary selected item index, or minus one for no selection.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get
        {
            int value = ConfigSelectedIndex;
            return value >= 0 && value < Items.Count && Items[value].IsEnabled ? value : -1;
        }

        set
        {
            if (value < -1 || value >= Items.Count)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (value >= 0 && !Items[value].IsEnabled)
                return;
            _selected.Clear();
            if (value >= 0)
                _selected.Add(value);
            ConfigSelectedIndex = value;
            _anchor = value;
            _ensureSelection = true;
            Notify();
            EnsureVisible(value);
        }
    }

    /// <summary>
    /// Gets the primary selected item, or null when no enabled item is selected.
    /// </summary>
    public SelectorItem? SelectedItem => SelectedIndex < 0 ? null : Items[SelectedIndex];

    /// <summary>
    /// Gets a newly allocated snapshot of the selected item indices.
    /// </summary>
    public IReadOnlyList<int> SelectedIndices => new ReadOnlyCollection<int>(_selected.ToList());

    /// <summary>
    /// Identifies keyboard activation during the ItemActivated callback.
    /// </summary>
    public bool IsKeyboardActivation
    {
        get;
        private set;
    }

    /// <summary>Gets or sets the resolved scrollbar width through its style storage.</summary>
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
    /// Gets or sets the scrollbar thickness in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float ScrollBarThickness
    {
        get => ConfigScrollBarThickness;
        set => ConfigScrollBarThickness = value;
    }

    /// <summary>Gets or sets the resolved row height through its style storage.</summary>
    internal float ConfigItemHeight
    {
        get => _styleItemHeight.Value;
        set
        {
            if (_styleItemHeight.SetLocal(value))
                NotifyPropertyChanged(ItemHeightChangedArgs);
        }
    }

    /// <summary>Gets or sets the resolved multiple-selection policy through its style storage.</summary>
    internal bool ConfigMultiSelect
    {
        get => _styleMultiSelect.Value;
        set
        {
            if (_styleMultiSelect.SetLocal(value))
                NotifyPropertyChanged(MultiSelectChangedArgs);
        }
    }

    /// <summary>Gets or sets the resolved primary index through its style storage.</summary>
    internal int ConfigSelectedIndex
    {
        get => _styleSelectedIndex.Value;
        set
        {
            if (_styleSelectedIndex.SetLocal(value))
                NotifyPropertyChanged(SelectedIndexChangedArgs);
        }
    }

    /// <summary>Gets the lazily created collection owned by this list.</summary>
    internal IList<SelectorItem> ConfigItems => _ownedItems ??= new(this, ItemsCollectionArgs);
}

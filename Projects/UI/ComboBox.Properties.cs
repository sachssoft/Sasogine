using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Sachssoft.Engine.Controls;

public sealed partial class ComboBox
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

    /// <summary>Formats the selected data item independently from the popup row.</summary>
    public ITemplate<object?, string>? SelectedTextTemplate
    {
        get => _selectedTextTemplate;
        set
        {
            if (ReferenceEquals(_selectedTextTemplate, value))
                return;
            _selectedTextTemplate = value;
            InvalidateMeasure();
        }
    }

    /// <summary>Gets or sets the control template displayed while the dropdown is closed.</summary>
    public ITemplate<object?, Control>? SelectedContentTemplate
    {
        get => _selectedContentTemplate;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_selectedContentTemplate, value))
                return;
            _selectedContentTemplate = value;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ComboBox";

    /// <summary>
    /// Gets items.
    /// </summary>
    public IList<SelectorItem> Items => _dataItems?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<SelectorItem>(ConfigItems)
        : ConfigItems;

    /// <summary>
    /// Gets is drop down open.
    /// </summary>
    public bool IsDropDownOpen => _popup is not null;

    /// <summary>
    /// Gets or sets the selected enabled item index, or minus one for no selection.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get
        {
            int i = ConfigSelectedIndex;
            return i >= 0 && i < Items.Count && Items[i].IsEnabled ? i : -1;
        }

        set
        {
            if (value < -1 || value >= Items.Count)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (value >= 0 && !Items[value].IsEnabled)
                return;
            ConfigSelectedIndex = value;
            Notify();
        }
    }

    /// <summary>
    /// Gets selected item.
    /// </summary>
    public SelectorItem? SelectedItem => SelectedIndex < 0 ? null : Items[SelectedIndex];

    /// <summary>Gets or sets the resolved placeholder through its style storage.</summary>
    internal string ConfigPlaceholder
    {
        get => _stylePlaceholder.Value;
        set
        {
            if (_stylePlaceholder.SetLocal(value))
                NotifyPropertyChanged(PlaceholderChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the text displayed when no item is selected; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public string Placeholder
    {
        get => ConfigPlaceholder;
        set => ConfigPlaceholder = value;
    }

    /// <summary>Gets or sets the resolved item height through its style storage.</summary>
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
    /// Gets or sets the row height in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ItemHeight
    {
        get => ConfigItemHeight;
        set => ConfigItemHeight = value;
    }

    /// <summary>Gets or sets the resolved selected index through its style storage.</summary>
    internal int ConfigSelectedIndex
    {
        get => _styleSelectedIndex.Value;
        set
        {
            if (_styleSelectedIndex.SetLocal(value))
                NotifyPropertyChanged(SelectedIndexChangedArgs);
        }
    }

    /// <summary>Gets or sets the resolved max drop down height through its style storage.</summary>
    internal float ConfigMaxDropDownHeight
    {
        get => _styleMaxDropDownHeight.Value;
        set
        {
            if (_styleMaxDropDownHeight.SetLocal(value))
                NotifyPropertyChanged(MaxDropDownHeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the maximum dropdown height in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float MaxDropDownHeight
    {
        get => ConfigMaxDropDownHeight;
        set => ConfigMaxDropDownHeight = value;
    }

    /// <summary>Gets the lazily initialized collection owned by this control.</summary>
    internal IList<SelectorItem> ConfigItems => _ownedItems ??= new(this, ItemsCollectionArgs);
}

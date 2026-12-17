using System.Collections;

namespace Sachssoft.Engine.Controls;

public partial class ItemsControl
{
    /// <summary>Gets the editable direct items. Changes are rejected while ItemsSource is assigned.</summary>
    public ItemCollection Items
    {
        get;
    }

    /// <summary>Gets or sets the external source; null restores direct items.</summary>
    /// <remarks>Assigning a source requires an empty direct collection. Observable sources are
    /// subscribed while attached to a workspace; reattachment refreshes changes made while detached.
    /// Call RefreshItems after changing a non-observable source.</remarks>
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            VerifyTreeMutation();

            if (ReferenceEquals(_itemsSource, value))
                return;

            if (value is not null && Items.Count != 0)
                throw new InvalidOperationException("Clear direct Items before assigning ItemsSource.");
            Unsubscribe();
            _itemsSource = value;
            Subscribe();
            RefreshItems();
            NotifyPropertyChanged(ItemsSourceChangedArgs);
        }
    }

    /// <summary>Gets or sets the factory creating a fresh unowned control for each source item.</summary>
    /// <remarks>Null uses ItemContainer and ContentControl's text/control presentation.
    /// Replacing this template recreates presentations at the next preparation boundary.</remarks>
    public ITemplate<object?, Control>? ItemTemplate
    {
        get => _itemTemplate;
        set
        {
            VerifyTreeMutation();

            if (ReferenceEquals(_itemTemplate, value))
                return;

            if (ItemsPanelRoot is VirtualizingPanel && value is not null and not IRecyclingItemTemplate)
                throw new InvalidOperationException("A virtualizing panel requires a recycling item template.");
            _itemTemplate = value;
            _templateDirty = true;
            RefreshItems();
            NotifyPropertyChanged(ItemTemplateChangedArgs);
        }
    }

    /// <summary>Gets or sets the factory for the items layout. Null creates a vertical stack.</summary>
    /// <remarks>The factory must return an empty unowned container. Existing presentations are
    /// transferred into the new panel without recreating their content.</remarks>
    public ITemplate<ItemsControl, ContainerControl>? ItemsPanel
    {
        get => _itemsPanel;
        set
        {
            VerifyTreeMutation();

            if (ReferenceEquals(_itemsPanel, value))
                return;
            ContainerControl next = value is null ? new Layouts.StackPanel()
                : value.Create(this) ?? throw new InvalidOperationException("The panel template returned null.");
            ValidateChild(next);

            if (next.Children.Count != 0)
                throw new InvalidOperationException("An items panel template must create an empty container.");
            ContainerControl previous = ItemsPanelRoot;

            if (next is VirtualizingPanel && _itemTemplate is not null and not IRecyclingItemTemplate)
                throw new InvalidOperationException("A virtualizing panel requires a recycling item template.");

            bool wasVirtual = previous is VirtualizingPanel;
            bool isVirtual = next is VirtualizingPanel;

            foreach (Control presentation in _presentations)
                previous.Remove(presentation);

            if (previous is VirtualizingPanel previousVirtual)
            {
                ClearVirtualPool(previousVirtual);
                previousVirtual.ItemsOwner = null;
                _virtualSource = null;
            }

            Control host = next;

            if (next is VirtualizingPanel virtualPanel)
            {
                virtualPanel.ItemsOwner = this;
                host = new ScrollViewer { Content = next, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden };
            }

            if (wasVirtual || isVirtual)
            {
                _presentations.Clear();
                _sources.Clear();
                RefreshItems();
            }
            _panelRoot = next;
            SetOwnedControl(ref _panel, host, ItemsPanelRootChangedArgs);

            foreach (Control presentation in _presentations)
                next.Add(presentation);
            _itemsPanel = value;
            NotifyPropertyChanged(ItemsPanelChangedArgs);
        }
    }

    /// <summary>Gets the owned container created by the active panel template.</summary>
    public ContainerControl ItemsPanelRoot => _panelRoot;

    /// <summary>Gets the number of source items in the last synchronized layout.</summary>
    public int ItemCount => ItemsPanelRoot is VirtualizingPanel ? _virtualSource?.Count ?? 0 : _presentations.Count;

    /// <summary>Gets the viewport created for a virtualizing panel.</summary>
    public ScrollViewer? ItemsScrollViewer => _panel as ScrollViewer;

    /// <summary>Gets or sets the optional selection lookup used by a selector that hosts these items.</summary>
    internal Func<int, bool>? SelectionState
    {
        get;
        set;
    }

    /// <summary>Gets or sets the selector that should retain keyboard focus when a row is recycled.</summary>
    internal Control? SelectionOwner
    {
        get;
        set;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(ItemsControl);

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls;

public partial class TreeView
{
    /// <summary>Gets or sets the recyclable visual template for the visible content of each node.</summary>
    /// <remarks>The data context is the node value, or the node itself if no value is supplied. Expansion and icons remain owned by the tree.</remarks>
    public IRecyclingItemTemplate? NodeContentTemplate
    {
        get => _nodeContentTemplate;
        set => SetNotify(ref _nodeContentTemplate, value, NodeContentTemplateArgs);
    }

    /// <summary>Gets the lazily initialized tree data projection.</summary>
    private ItemsProjection<TreeViewItem> Projection => _dataItems ??= new ItemsProjection<TreeViewItem>(InvalidateMeasure);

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
    public ITemplate<object?, TreeViewItem>? NodeTemplate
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

    /// <summary>
    /// Gets root items.
    /// </summary>
    public IList<TreeViewItem> Items => _dataItems?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<TreeViewItem>(ConfigItems)
        : ConfigItems;

    /// <summary>
    /// Gets or sets selection by item identity.
    /// </summary>
    public TreeViewItem? SelectedItem
    {
        get => ConfigSelectedItem;
        set
        {
            ConfigSelectedItem = value;
            _ensureVisible = true;
            Notify();
        }
    }

    /// <summary>
    /// Gets the count of visible rows.
    /// </summary>
    public int VisibleCount => _rows.Count;

    /// <summary>
    /// Gets the independent horizontal scrollbar.
    /// </summary>
    public ScrollBar HorizontalScrollBar
    {
        get;
    }

    /// <summary>
    /// Gets the independent vertical scrollbar.
    /// </summary>
    public ScrollBar VerticalScrollBar
    {
        get;
    }

    /// <summary>
    /// Gets the row viewport.
    /// </summary>
    public Bounds2 ViewportBounds => _viewport;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "TreeView";

    /// <summary>Gets the row height committed during preparation.</summary>
    private float RowHeight => _height.NewValue;

    /// <summary>Gets the indentation committed during preparation.</summary>
    private float EffectiveIndent => _indent.NewValue;

    /// <summary>Gets or sets the resolved scroll bar thickness through its style storage.</summary>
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

    /// <summary>Gets or sets the resolved command through its style storage.</summary>
    internal System.Windows.Input.ICommand? ConfigCommand
    {
        get => _styleCommand.Value;
        set
        {
            if (_styleCommand.SetLocal(value))
                NotifyPropertyChanged(CommandChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the command invoked when a tree node is activated; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public System.Windows.Input.ICommand? Command
    {
        get => ConfigCommand;
        set => ConfigCommand = value;
    }

    /// <summary>Gets or sets the resolved command parameter through its style storage.</summary>
    internal object? ConfigCommandParameter
    {
        get => _styleCommandParameter.Value;
        set
        {
            if (_styleCommandParameter.SetLocal(value))
                NotifyPropertyChanged(CommandParameterChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the activation command parameter; null uses the selected node.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public object? CommandParameter
    {
        get => ConfigCommandParameter;
        set => ConfigCommandParameter = value;
    }

    /// <summary>Gets or sets the resolved indent through its style storage.</summary>
    internal float ConfigIndent
    {
        get => _styleIndent.Value;
        set
        {
            if (_styleIndent.SetLocal(value))
                NotifyPropertyChanged(IndentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative indentation per tree level in logical UI units.
    /// Defaults to 20; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Indent
    {
        get => ConfigIndent;
        set => ConfigIndent = value;
    }

    /// <summary>Gets the lazily initialized collection owned by this control.</summary>
    internal IList<TreeViewItem> ConfigItems => _ownedItems ??= new(this, ItemsCollectionArgs);

    /// <summary>Gets or sets the stored selected node and notifies when its identity changes.</summary>
    internal TreeViewItem? ConfigSelectedItem
    {
        get => _storedSelectedItem;
        set => SetNotify(ref _storedSelectedItem, value, SelectedItemStorageArgs);
    }
}

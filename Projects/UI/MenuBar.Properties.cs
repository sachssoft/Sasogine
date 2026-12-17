using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls;

public partial class MenuBar
{
    private ItemsProjection<MenuEntry> Projection => _dataItems ??= new ItemsProjection<MenuEntry>(InvalidateMeasure);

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
    public ITemplate<object?, MenuEntry>? ItemTemplate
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
    /// Gets or sets whether atlas skin parts are used; false draws solid menu backgrounds and glyphs.
    /// </summary>
    public bool UseSkin { get => _useSkin; set => SetNotify(ref _useSkin, value, UseSkinArgs); }

    /// <summary>
    /// Gets the command and separator entries displayed by this menu.
    /// </summary>
    public IList<MenuEntry> Items => _dataItems?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<MenuEntry>(ConfigItems)
        : ConfigItems;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "MenuBar";

    /// <inheritdoc/>
    protected override bool UseSkinFocus => UseSkin;

    /// <summary>Gets the effective command row height.</summary>
    private float RowHeight => ConfigItemHeight;

    /// <summary>Gets or sets the containing menu for closing a popup chain; null identifies a top-level menu.</summary>
    internal MenuBar? ParentMenu { get; set; }

    /// <summary>Gets or sets the effective styled command row height.</summary>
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

    /// <summary>Gets the lazily created entry collection that invalidates this menu on changes.</summary>
    internal IList<MenuEntry> ConfigItems => _ownedItems ??= new(this, ItemsCollectionArgs);
}

using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Demonstrates adaptive layouts and virtualized item presentations.</summary>
internal sealed class ControlsLayoutsPage : Grid
{
    /// <summary>Creates four independent layout samples with scrollable virtual collections.</summary>
    public ControlsLayoutsPage()
    {
        Padding = new Insets2(16);
        Spacing = 12;
        for (int i = 0; i < 2; i++)
        {
            Columns.Add(new GridColumn { Width = GridLength.Proportion() });
            Rows.Add(new GridRow { Height = GridLength.Proportion() });
        }

        var adaptive = new AdaptiveTilePanel { PreferredTileSize = new Size2(100, 48), MinTileSize = new Size2(64, 32), Spacing = 6 };
        for (int i = 1; i <= 24; i++)
            adaptive.Add(new Button { Content = $"Tile {i}" });
        AddSample("AdaptiveTilePanel", new ScrollViewer { Content = adaptive, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden }, 0, 0);

        AddSample("VirtualStackPanel - 10,000 items", CreateVirtual(() => new VirtualStackPanel { ItemHeight = 32, Spacing = 4 }), 0, 1);
        AddSample("VirtualTilePanel - 10,000 items", CreateVirtual(() => new VirtualTilePanel { Columns = 3, TileSize = new Size2(100, 48), Spacing = 4 }), 1, 0);
        AddSample("VirtualAdaptiveTilePanel - 10,000 items", CreateVirtual(() => new VirtualAdaptiveTilePanel { PreferredTileSize = new Size2(100, 48), Spacing = 4 }), 1, 1);
    }

    /// <summary>Creates a virtual collection with a typed recycling template.</summary>
    /// <param name="factory">Creates the virtual layout container.</param>
    /// <returns>The items host with its own scrolling viewport.</returns>
    private static ItemsControl CreateVirtual(Func<ContainerControl> factory)
    {
        var items = new ItemsControl
        {
            ItemsPanel = new DelegateTemplate<ItemsControl, ContainerControl>(_ => factory()),
            ItemTemplate = new RecyclingItemTemplate<TextBlock>(() => new TextBlock(), (control, item) => control.Text = item?.ToString() ?? string.Empty),
            ItemsSource = Enumerable.Range(1, 10000).Select(i => $"Item {i:00000}").ToArray()
        };
        return items;
    }

    /// <summary>Places a labeled sample in the gallery grid.</summary>
    /// <param name="title">The sample heading.</param>
    /// <param name="sample">The layout demonstration.</param>
    /// <param name="row">The target row.</param>
    /// <param name="column">The target column.</param>
    private void AddSample(string title, Control sample, int row, int column)
    {
        var card = new Grid { Spacing = 6 };
        card.Rows.Add(new GridRow { Height = GridLength.Auto });
        card.Rows.Add(new GridRow { Height = GridLength.Proportion() });
        var label = new Label { Text = title, Height = 28 };
        card.Children.Add(label);
        card.Cells.Put(label);
        card.Children.Add(sample);
        card.Cells.Put(sample, row: 1);
        Children.Add(card);
        Cells.Put(card, row: row, column: column);
    }
}

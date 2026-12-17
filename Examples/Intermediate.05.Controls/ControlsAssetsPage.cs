using Sachssoft.Engine.Assets.Graphics;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Demonstrates asset metadata, reference selection and retained carousel pages.</summary>
internal sealed class ControlsAssetsPage : StackPanel
{
    /// <summary>Creates asset browsing and navigation examples without loading external textures.</summary>
    public ControlsAssetsPage()
    {
        Padding = new Insets2(20);
        Spacing = 8;
        var assets = new AssetItem[24];
        for (int i = 0; i < assets.Length; i++)
            assets[i] = new AssetItem(new Texture2DAsset($"example.texture.{i}"), $"Texture {i + 1}", "Texture");

        var search = new TextBox { Placeholder = "Filter assets", Height = 32 };
        var view = new AssetView { Source = assets, Height = 180 };
        search.TextChanged += (_, _) => view.FilterText = search.Text;
        Add(search);
        Add(view);

        var picker = new ReferencePicker { Source = assets, Height = 36 };
        Add(picker);
        var browse = new Button { Content = "Open asset picker", Height = 36 };
        browse.Clicked += async (_, _) =>
        {
            if (Workspace is not Workspace owner) return;
            var dialog = new AssetPickerDialog();
            dialog.Assets.Source = assets;
            if (await dialog.ShowAsync(owner) == DialogResult.OK && dialog.SelectedAsset is { } selected)
                picker.SelectAsset(selected);
        };
        Add(browse);

        var carousel = new Carousel { Height = 100, ShowIndicators = true, IsLooping = true };
        for (int i = 1; i <= 3; i++)
            carousel.Add(new TextBlock { Text = $"Page {i}" });
        Add(carousel);
        var navigation = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var previous = new Button { Content = "Previous", Width = 120, Height = 32 };
        var next = new Button { Content = "Next", Width = 120, Height = 32 };
        previous.Clicked += (_, _) => carousel.Previous();
        next.Clicked += (_, _) => carousel.Next();
        navigation.Add(previous);
        navigation.Add(next);
        Add(navigation);
    }
}

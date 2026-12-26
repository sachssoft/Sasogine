using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Controls.Examples;
/// <summary>A working atlas-backed gallery. The host supplies device snapshots, font and skin.</summary>
internal sealed class ControlsExampleView
{
    /// <summary>Stores the editable gallery model.</summary>
    private readonly GalleryViewModel _model = new();

    /// <summary>Displays the latest interaction feedback.</summary>
    private readonly TextBlock _status = new()
    {
        Text = "Ready. Tab navigates. Escape closes popups."
    };

    /// <summary>Stores the file dialog activation button.</summary>
    private readonly Button _openFile;

    /// <summary>Creates all controls with central styles and commands for each dialog.</summary>
    /// <param name="changeSkin">Optional callback to select a built-in skin.</param>
    public ControlsExampleView(Action<string>? changeSkin = null)
    {
        var tabs = new TabControl()
        {
            Background = Color.Transparent.ToBrush()
        };
        Workspace = new Workspace(tabs);
        var registry = Workspace.Registry;
        registry.Styles.Register("Gallery.Page", new Style { BasedOn = "StackPanel", Padding = new Insets2(24), Spacing = 14, Background = new Color(17, 24, 35).ToBrush() });
        registry.Styles.Register("Gallery.Column", new Style { BasedOn = "StackPanel", Width = 340, Spacing = 10, Padding = new Insets2(16), Background = new Color(25, 35, 49).ToBrush() });
        registry.Styles.Register("Gallery.Heading", new Style { BasedOn = "Label", Foreground = new Color(65, 199, 223).ToBrush(), Height = 28 });
        var page = new StackPanel()
        {
            StyleId = "Gallery.Page"
        };
        tabs.Items.Add(new TabItem() { HeaderContent = "Controls", Content = page, Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem() { HeaderContent = "Grid, table & commands", Content = new ControlsDataPage(Workspace), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem() { HeaderContent = "Tree, input & dates", Content = new ControlsAdvancedPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem() { HeaderContent = "Curve editor", Content = new ControlsCurvePage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem() { HeaderContent = "Tools & scripts", Content = new ControlsToolsPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem() { HeaderContent = "Bars & toolbox", Content = new ControlsBarsPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem() { HeaderContent = "Fonts", Content = new ControlsFontsPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Buttons, display & progress", Content = new ScrollViewer { Content = new ControlsNativePage(), HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden }, Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Assets & navigation", Content = new ControlsAssetsPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Layouts", Content = new ControlsLayoutsPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Inspector", Content = new ControlsInspectorPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Styling & states", Content = new ScrollViewer { Content = new ControlsStylingPage(), HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden }, Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Canvas & splitters", Content = new ControlsCanvasPage(), Padding = Insets2.Zero });
        tabs.Items.Add(new TabItem { HeaderContent = "Scene & timeline", Content = new ControlsViewportPage(), Padding = Insets2.Zero });
        var menu = new MenuBar();
        var file = new MenuItem
        {
            Text = "&File"
        };
        file.Items.Add(new MenuItem { Text = "Open file...", ShortcutText = "Ctrl+O", ShortcutKey = Keys.O, ShortcutControl = true, Action = () => OpenFile() });
        file.Items.Add(new MenuItem { Text = "Choose folder...", Action = () => OpenFolder() });
        file.Items.Add(new MenuSeparator());
        file.Items.Add(new MenuItem { Text = "About", Action = () => ShowMessage() });
        menu.Items.Add(file);
        menu.Items.Add(new MenuItem { Text = "&Color", Action = () => PickColor() });
        if (changeSkin is not null)
        {
            var skins = new MenuItem
            {
                Text = "&Skin"
            };
            foreach (string id in new[]
            {
                "dark",
                "light",
                "modern",
                "futuristic",
                "medieval"
            }

            )
                skins.Items.Add(new MenuItem { Text = id, Action = () => changeSkin(id) });
            menu.Items.Add(skins);
        }

        page.Add(menu);
        page.Add(new Label() { StyleId = "Gallery.Heading", Text = "SASOGINE  /  CONTROLS" });
        var columns = new StackPanel()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 16,
            Height = 530
        };
        page.Add(columns);
        StackPanel Column(string title)
        {
            var column = new StackPanel()
            {
                StyleId = "Gallery.Column"
            };
            column.Add(new Label() { StyleId = "Gallery.Heading", Text = title });
            columns.Add(column);
            return column;
        }

        var input = Column("Input & selection");
        input.Add(new TextBox() { Placeholder = "Type text here...", Height = 36 });
        var notes = new TextBox
        {
            AcceptsReturn = true,
            Height = 82,
            ToolTip = "Two-way MVVM binding with explicit typed delegates; no reflection."
        };
        Workspace.Bindings.Add(new PropertyBinding<GalleryViewModel, string>(_model, nameof(GalleryViewModel.Notes), static model => model.Notes, notes, nameof(TextBox.Text), value => notes.Text = value, () => notes.Text, static (model, value) => model.Notes = value));
        input.Add(notes);
        input.Add(new CheckBox() { Content = new TextBlock { Text = "Enable snapping" }, IsChecked = true, Height = 30 });
        input.Add(new CheckBox() { Content = new TextBlock { Text = "Mixed / three state" }, IsThreeState = true, IsChecked = null, Height = 30 });
        input.Add(new RadioButton() { Content = new TextBlock { Text = "Perspective" }, GroupName = "camera", IsChecked = true, Height = 30 });
        input.Add(new RadioButton() { Content = new TextBlock { Text = "Orthographic" }, GroupName = "camera", Height = 30 });
        input.Add(new ToggleButton() { Content = new TextBlock { Text = "Toggle grid" }, IsChecked = true, Height = 36 });
        var options = new WrapPanel()
        {
            Height = 38,
            Spacing = 8
        };
        options.Add(new SelectorButton() { Content = new TextBlock { Text = "Move" }, GroupName = "tool", IsChecked = true, Width = 90, Height = 34 });
        options.Add(new SelectorButton() { Content = new TextBlock { Text = "Rotate" }, GroupName = "tool", Width = 90, Height = 34 });
        input.Add(options);
        var combo = new ComboBox()
        {
            Height = 36
        };
        foreach (string item in new[]
        {
            "Sachssoft Dark",
            "Custom style",
            "Inherited style"
        }

        )
            combo.Items.Add(new SelectorItem(item));
        combo.SelectedIndex = 0;
        input.Add(combo);
        var values = Column("Ranges & collections");
        var slider = new Slider()
        {
            Value = 62,
            Height = 30
        };
        slider.ValueChanged += (_, _) => _status.Text = $"Slider: {slider.Value:0}";
        values.Add(slider);
        values.Add(new ScrollBar() { Orientation = Orientation.Horizontal, ViewportSize = 30, Value = 32, Height = 18 });
        var list = new ListBox()
        {
            Height = 166,
            MultiSelect = true
        };
        for (int i = 0; i < 14; i++)
            list.Items.Add(new SelectorItem($"Library {i + 1:00}"));
        list.SelectedIndex = 2;
        values.Add(list);
        var tiles = new TiledPanel()
        {
            TileSize = new Size2(80, 40),
            Columns = 3,
            Spacing = 6
        };
        for (int i = 0; i < 18; i++)
            tiles.Add(new Button() { Content = new TextBlock { Text = $"Tile {i + 1}" } });
        values.Add(new ScrollViewer() { Height = 166, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = tiles });
        var actions = Column("Windows & dialogs");
        void Action(string caption, Action action)
        {
            var button = new Button()
            {
                Content = new TextBlock
                {
                    Text = caption
                },
                Height = 36
            };
            button.Clicked += (_, _) => action();
            actions.Add(button);
        }

        var openContent = new StackPanel()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Background = Color.Transparent.ToBrush()
        };
        openContent.Add(new Image() { Region = "icon_folder_open", Width = 20, Height = 20 });
        openContent.Add(new Label() { Text = "Open file...", VerticalAlignment = LayoutAlignment.Center });
        registry.Styles.Register(new Style("Gallery.ImageButton", "Button") { ["Height"] = "36", ["Padding"] = "12,7" });
        var open = new Button()
        {
            Content = openContent,
            StyleId = "Gallery.ImageButton"
        };
        _openFile = open;
        actions.Add(open);
        Action("Select folder...", () => OpenFolder());
        Action("Choose color...", () => PickColor());
        Action("Message box...", () => ShowMessage());
        Action("Modeless window", () => Workspace.ShowWindow(new Window() { Title = "Movable / resizable", Width = 420, Height = 230, Content = new Label() { Text = "Drag the title bar or the bottom-right grip.", WrapText = true } }));
        var context = new ContextMenu();
        context.Items.Add(new MenuItem { Text = "First command", Action = () => _status.Text = "Context command executed." });
        var submenu = new MenuItem
        {
            Text = "More options"
        };
        submenu.Items.Add(new MenuItem { Text = "Nested command", Action = () => _status.Text = "Submenu command executed." });
        context.Items.Add(submenu);
        Action("Context menu...", () => Workspace.ShowPopup(context, new Bounds2(760, 380, 220, 120)));
        actions.Add(new ColorPlane() { Height = 174, SelectedColor = new Color(65, 199, 223) });
        page.Add(_status);
    }

    /// <summary>Gets the input and rendering root.</summary>
    public Workspace Workspace { get; }

    /// <summary>Applies the active palette to application-specific gallery decorations.</summary>
    /// <param name="skin">The active skin.</param>
    public void ApplyPalette(ControlSkin skin)
    {
        Workspace.Registry.Styles["Gallery.Page"].Background = skin.GetColor("canvas").ToBrush();
        Workspace.Registry.Styles["Gallery.Column"].Remove("Background");
        Workspace.Registry.Styles["Gallery.Heading"].Foreground = skin.GetColor("accent").ToBrush();
    }

    /// <summary>Polls activation pulses immediately after the root processes input.</summary>
    public void Update()
    {
        if (_openFile.IsPressed)
            OpenFile();
    }

    /// <summary>Opens the file selection dialog.</summary>
    private async void OpenFile()
    {
        var dialog = new OpenFileDialog()
        {
            InitialDirectory = AppContext.BaseDirectory
        };
        dialog.Filters.Add(new FileDialogFilter("All files", "*"));
        if (await dialog.ShowAsync(Workspace) == DialogResult.OK)
            Workspace.Post(() => _status.Text = dialog.SelectedPath ?? "");
    }

    /// <summary>Opens the folder selection dialog.</summary>
    private async void OpenFolder()
    {
        var dialog = new FolderSelectorDialog()
        {
            InitialDirectory = AppContext.BaseDirectory
        };
        if (await dialog.ShowAsync(Workspace) == DialogResult.OK)
            Workspace.Post(() => _status.Text = dialog.SelectedPath ?? "");
    }

    /// <summary>Opens the color selection dialog.</summary>
    private async void PickColor()
    {
        var dialog = new ColorPickerDialog()
        {
            SelectedColor = new Color(65, 199, 223)
        };
        if (await dialog.ShowAsync(Workspace) == DialogResult.OK)
            Workspace.Post(() => _status.Text = $"Color: {dialog.SelectedColor}");
    }

    /// <summary>Displays the example message box.</summary>
    private void ShowMessage() => _ = MessageBox.ShowAsync(Workspace, "All controls share the same atlas, style registry and input lifecycle.", "Sasogine Controls", MessageBoxButtons.OKCancel);
}

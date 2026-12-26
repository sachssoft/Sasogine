using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Graphics.Text;
using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// Represents uiregistry.
/// </summary>
public sealed class UIRegistry
{
    private readonly Dictionary<string, Func<Control>> _factories = new(StringComparer.Ordinal);

    /// <summary>Stores metadata only when requested by an editor.</summary>
    private ControlMetadataRegistry? _metadata;
    /// <summary>
    /// Creates the standard styles and all built-in control factories.
    /// </summary>
    /// <param name = "fonts">The borrowed engine registry, or null to create a registry.</param>
    /// <param name = "fontBackend">The optional caller-owned backend used to resolve fonts.</param>
    public UIRegistry(FontRegistry? fonts = null, IFontBackend? fontBackend = null)
    {
        Fonts = fonts ?? new FontRegistry();
        FontBackend = fontBackend;
        Converters = new ValueConverterRegistry(Brushes);
        Styles = CreateStandardStyles();
        Register("Panel", static () => new Panel());
        Register(nameof(ItemsControl), static () => new ItemsControl());
        Register(nameof(SegmentedControl), static () => new SegmentedControl());
        Register(nameof(Canvas), static () => new Canvas());
        Register(nameof(CanvasItem), static () => new CanvasItem());
        Register("StackPanel", static () => new StackPanel());
        Register("Label", static () => new Label());
        Register("TextBlock", static () => new TextBlock());
        Register("SceneViewport", static () => new SceneViewport());
        Register("Button", static () => new Button());
        Register("InspectorView", static () => new Inspection.InspectorView());
        RegisterControls();
    }

    /// <summary>
    /// Gets the existing engine registry borrowed by this UI. Register families before updating.
    /// </summary>
    public FontRegistry Fonts { get; }
    /// <summary>Gets the optional backend for this workspace's text.</summary>
    public IFontBackend? FontBackend { get; }
    /// <summary>
    /// Gets the styles owned by this root.
    /// </summary>
    public StyleRegistry Styles { get; }

    /// <summary>Gets named brushes, including the active skin and local overrides.</summary>
    public BrushRegistry Brushes
    {
        get;
    } = new();

    /// <summary>Gets named texture regions, including the active skin and local overrides.</summary>
    public TextureRegionRegistry TextureRegions
    {
        get;
    } = new();
    /// <summary>
    /// Gets explicit style converters.
    /// </summary>
    public ValueConverterRegistry Converters
    {
        get;
    }
    /// <summary>
    /// Gets the explicit built-in and application-specific inspector editor factories.
    /// </summary>
    public Inspection.InspectorEditorRegistry InspectorEditors { get; } = new();
    /// <summary>
    /// Gets the exact-type property clipboard shared by inspectors using this registry.
    /// </summary>
    public Inspection.InspectorClipboard InspectorClipboard { get; } = new();
    /// <summary>
    /// Gets the lazily registered control metadata for editor tooling.
    /// </summary>
    public ControlMetadataRegistry Metadata
    {
        get
        {
            if (_metadata is null)
            {
                var metadata = new ControlMetadataRegistry();
                SasogineMetadataRegistration.Register(metadata);
                _metadata = metadata;
            }

            return _metadata;
        }
    }

    /// <summary>
    /// Gets the number of control factories.
    /// </summary>
    public int Count => _factories.Count;
    /// <summary>
    /// Gets explicit factory names.
    /// </summary>
    public IEnumerable<string> Kinds => _factories.Keys;

    /// <summary>
    /// Registers a custom control factory. Ordinary new expressions need no registration.
    /// </summary>
    public void Register<T>(string name, Func<T> factory)
        where T : Control
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factories.Add(name, () => factory());
    }

    /// <summary>
    /// Creates an unowned control using a built-in or explicit custom factory.
    /// </summary>
    public Control Create(string name)
    {
        var control = _factories[name]();
        if (control.Workspace is not null || control.Parent is not null || control.FactoryRegistry is not null)
            throw new InvalidOperationException("Factory returned an owned control.");
        control.FactoryRegistry = this;
        return control;
    }

    internal static StyleRegistry CreateStandardStyles()
    {
        var styles = new StyleRegistry();
        styles.Register("Control", new Style());
        styles.Register("SceneViewport", new Style("SceneViewport", "Control"));
        // Named layout styles remain available as explicit style bases; layout instances have no implicit style.
        styles.Register("Panel", new Style { BasedOn = "Control" });
        styles.Register(nameof(ItemsControl), new Style { BasedOn = "Panel", Padding = Insets2.Zero });
        styles.Register(nameof(SegmentedControl), new Style { BasedOn = nameof(ItemsControl), IsFocusable = true, Padding = Insets2.Zero, Orientation = Orientation.Horizontal, Spacing = 0 });
        styles.Register("SegmentedControl.Segment", new Style { BasedOn = "ContentControl", IsFocusable = false, Padding = new Insets2(12, 7), MinHeight = 32, Background = new Color(48, 52, 64).ToBrush(), HoverBackground = new Color(64, 72, 92).ToBrush(), PressedBackground = new Color(36, 84, 132).ToBrush(), DisabledBackground = new Color(32, 34, 40).ToBrush() });
        styles.Register(nameof(Canvas), new Style { BasedOn = "Panel", Padding = Insets2.Zero, IsFocusable = true });
        styles.Register("StackPanel", new Style { BasedOn = "Panel" });
        styles.Register("Inspector.MultiValue", new Style { BasedOn = "Grid", Spacing = 4, Background = Color.Transparent.ToBrush(), BorderThickness = 0 });
        styles.Register("Inspector.PropertyMenu", new Style { BasedOn = "Control", IsFocusable = true, Width = 26, Height = 30, Padding = Insets2.Zero, Background = new Color(32, 35, 42).ToBrush(), HoverBackground = new Color(53, 59, 70).ToBrush(), PressedBackground = new Color(23, 26, 32).ToBrush(), DisabledBackground = new Color(28, 30, 35).ToBrush(), Foreground = new Color(230, 233, 239).ToBrush(), DisabledForeground = new Color(115, 121, 132).ToBrush(), BorderThickness = 0, VerticalAlignment = LayoutAlignment.Start });
        styles.Register("Inspector.Component", new Style { BasedOn = "Grid", Spacing = 2, Background = Color.Transparent.ToBrush(), BorderThickness = 0 });
        styles.Register("Label", new Style { BasedOn = "Control" });
        styles.Register("Button", new Style { BasedOn = "ContentControl", IsFocusable = true, Padding = new Insets2(12, 7), Background = new Color(48, 52, 64).ToBrush(), ContentHorizontalAlignment = LayoutAlignment.Center, HoverBackground = new Color(64, 72, 92).ToBrush(), PressedBackground = new Color(36, 84, 132).ToBrush(), DisabledBackground = new Color(32, 34, 40).ToBrush(), FocusedBorder = new Color(100, 180, 255).ToBrush() });
        AddStandardStyles(styles);
        return styles;
    }

    /// <summary>
    /// Gets or sets skin.
    /// </summary>
    public ControlSkin? Skin { get; internal set; }
    internal Dictionary<string, SkinStyleState> SkinStyles { get; } = new(StringComparer.Ordinal);
    /// <summary>
    /// Gets or sets clipboard.
    /// </summary>
    public IClipboardService? Clipboard { get; set; }
    /// <summary>
    /// Gets or sets file system.
    /// </summary>
    public IFileDialogProvider FileSystem { get; set; } = new LocalFileDialogProvider();
    /// <summary>Gets the resolved brush baselines captured when the active skin was applied.</summary>
    internal Dictionary<string, Dictionary<string, Brush?>> SkinBrushes { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the textual brush references and literals in the original skin baselines, independent of later style edits.</summary>
    internal Dictionary<string, Dictionary<string, (string Reference, string? Name)>> SkinBrushReferences { get; } = new(StringComparer.Ordinal);

    private void RegisterControls()
    {
        Register("DropDownButton", static () => new DropDownButton());
        Register(nameof(Hyperlink), static () => new Hyperlink());
        Register("SplitButton", static () => new SplitButton());
        Register("Carousel", static () => new Carousel());
        Register(nameof(PageIndicator), static () => new PageIndicator());
        Register("IconValueDisplay", static () => new IconValueDisplay());
        Register("EdgePanel", static () => new EdgePanel());
        Register("GroupBox", static () => new GroupBox());
        Register("ToolBar", static () => new ToolBar());
        Register("ToolStrip", static () => new ToolStrip());
        Register("ToolBox", static () => new ToolBox());
        Register("StatusBar", static () => new StatusBar());
        Register("StatusStrip", static () => new StatusStrip());
        Register("Expander", static () => new Expander());
        Register(nameof(Header), static () => new Header());
        Register("ValueBar", static () => new ValueBar());
        Register("ValueTextBox", static () => new ValueTextBox());
        Register("Chart", static () => new Chart());
        Register("ScriptTextBox", static () => new ScriptTextBox());
        Register("CurveControl", static () => new CurveControl());
        Register(nameof(TimelineControl), static () => new TimelineControl());
        Register(nameof(GridSplitter), static () => new GridSplitter());
        Register("TreeView", static () => new TreeView());
        Register("Calendar", static () => new Calendar());
        Register("DatePicker", static () => new DatePicker());
        Register(nameof(TimePicker), static () => new TimePicker());
        Register("RepeatButton", static () => new RepeatButton());
        Register("NumericSpinner", static () => new NumericSpinner());
        Register("Spinner", static () => new Spinner());
        Register("PasswordBox", static () => new PasswordBox());
        Register("ToolTip", static () => new ToolTip());
        Register("VirtualJoystick", static () => new VirtualJoystick());
        Register("Grid", static () => new Grid());
        Register("TabControl", static () => new TabControl());
        Register("TabItem", static () => new TabItem());
        Register("DataTable", static () => new DataTable());
        Register("ContentControl", static () => new ContentControl());
        Register(nameof(Border), static () => new Border());
        Register("Image", static () => new Image());
        Register("ToggleButton", static () => new ToggleButton());
        Register(nameof(ToggleSwitch), static () => new ToggleSwitch());
        Register("CheckBox", static () => new CheckBox());
        Register("RadioButton", static () => new RadioButton());
        Register("SelectorButton", static () => new SelectorButton());
        Register("RotationControl", static () => new RotationControl());
        Register(nameof(ProgressBar), static () => new ProgressBar());
        Register(nameof(Separator), static () => new Separator());
        Register("Slider", static () => new Slider());
        Register(nameof(RangeSlider), static () => new RangeSlider());
        Register("ScrollBar", static () => new ScrollBar());
        Register("ScrollViewer", static () => new ScrollViewer());
        Register("TextBox", static () => new TextBox());
        Register("ListBox", static () => new ListBox());
        Register("AssetView", static () => new AssetView());
        Register("AssetPickerDialog", static () => new AssetPickerDialog());
        Register("ReferencePicker", static () => new ReferencePicker());
        Register("ComboBox", static () => new ComboBox());
        Register("WrapPanel", static () => new WrapPanel());
        Register("TiledPanel", static () => new TiledPanel());
        Register(nameof(AdaptiveTilePanel), static () => new AdaptiveTilePanel());
        Register("MenuBar", static () => new MenuBar());
        Register("ContextMenu", static () => new ContextMenu());
        Register(nameof(Popup), static () => new Popup());
        Register("Window", static () => new Window());
        Register("Dialog", static () => new Dialog());
        Register("OpenFileDialog", static () => new OpenFileDialog());
        Register("FolderSelectorDialog", static () => new FolderSelectorDialog());
        Register("ColorPlane", static () => new ColorPlane());
        Register("ColorPickerDialog", static () => new ColorPickerDialog());
        Register("MessageBox", static () => new MessageBox());
    }

    private static void AddStandardStyles(StyleRegistry styles)
    {
        styles.Register("DropDownButton", new Style { BasedOn = "Button" });
        styles.Register("SplitButton", new Style { BasedOn = "Control" });
        styles.Register("ToolBar", new Style("ToolBar", "WrapPanel") { ["Padding"] = "6", ["Spacing"] = "6", ["LineSpacing"] = "6" });
        styles.Register("ToolStrip", new Style("ToolStrip", "WrapPanel") { ["Padding"] = "4", ["Spacing"] = "4", ["LineSpacing"] = "4", ["BorderThickness"] = "1" });
        styles.Register("ToolBox", new Style("ToolBox", "Panel") { ["Padding"] = "6", ["Spacing"] = "4" });
        styles.Register("StatusBar", new Style("StatusBar", "StackPanel") { ["Padding"] = "4", ["Spacing"] = "8", ["Orientation"] = "Horizontal" });
        styles.Register("StatusStrip", new Style("StatusStrip", "ContentControl") { ["Padding"] = "6,2", ["ContentHorizontalAlignment"] = "Start", ["ContentVerticalAlignment"] = "Center" });
        styles.Register("Carousel", new Style { BasedOn = "Control", IsFocusable = true });
        styles.Register("Carousel.Previous", new Style { BasedOn = "Button", Padding = Insets2.Zero, MinWidth = 0, MinHeight = 0 });
        styles.Register("Carousel.Next", new Style { BasedOn = "Button", Padding = Insets2.Zero, MinWidth = 0, MinHeight = 0 });
        styles.Register(nameof(PageIndicator), new Style { BasedOn = "Control", Padding = Insets2.Zero, Orientation = Orientation.Horizontal, IsFocusable = false });
        styles.Register("PageIndicator.Dot", new Style { BasedOn = "ToggleButton", Padding = Insets2.Zero, MinWidth = 0, MinHeight = 0, BorderThickness = 0, Background = Color.Transparent.ToBrush() });
        styles.Register("Carousel.Indicator", new Style { BasedOn = "PageIndicator.Dot", Padding = Insets2.Zero, MinWidth = 0, MinHeight = 0, BorderThickness = 0, Background = Color.Transparent.ToBrush() });
        styles.Register("IconValueDisplay", new Style { BasedOn = "Control", UseStyle = true, Spacing = 8, Padding = new Insets2(10, 6), Background = new Color(28, 35, 48).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1 });
        styles.Register("HeaderContentControl", new Style { BasedOn = "ContentControl", ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Stretch });
        styles.Register("EdgePanel", new Style { BasedOn = "StackPanel", Orientation = Orientation.Horizontal });
        styles.Register("GroupBox", new Style { BasedOn = "HeaderContentControl", ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Stretch, Background = new Color(28, 35, 48).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1 });
        styles.Register("Expander", new Style { BasedOn = "GroupBox" });
        styles.Register(nameof(Header), new Style { BasedOn = "GroupBox" });
        styles.Register("ValueTextBox", new Style { BasedOn = "Control" });
        styles.Register("ValueBar", new Style { BasedOn = "Control", IsFocusable = true, Padding = Insets2.Zero, MinHeight = 32, Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), HoverBackground = new Color(32, 68, 83).ToBrush(), PressedBackground = new Color(65, 130, 153).ToBrush(), BorderThickness = 1 });
        styles.Register("ValueTextBox.Range", new Style { BasedOn = "ValueBar" });
        styles.Register("ValueTextBox.Editor", new Style { BasedOn = "TextBox", MinWidth = 0, MinHeight = 0, Padding = new Insets2(8, 4) });
        styles.Register("ValueTextBox.Arrow", new Style { BasedOn = "RepeatButton", MinWidth = 0, MinHeight = 0, Padding = Insets2.Zero });
        styles.Register("Chart", new Style { BasedOn = "Control", Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), Padding = new Insets2(8) });
        styles.Register("ScriptTextBox", new Style { BasedOn = "TextBox" });
        styles.Register("CurveControl", new Style { BasedOn = "Control", IsFocusable = true, Padding = new Insets2(12), Background = new Color(16, 23, 34).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1, MinHeight = 160, Foreground = new Color(157, 179, 201).ToBrush() });
        styles.Register("TreeView", new Style { BasedOn = "ListBox", Padding = new Insets2(2), IsFocusable = true });
        styles.Register("Calendar", new Style { BasedOn = "Control", Padding = new Insets2(8), IsFocusable = true, Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1 });
        styles.Register("Calendar.DayText", new Style { BasedOn = "TextBlock" });
        styles.Register("Calendar.OutsideDayText", new Style { BasedOn = "Calendar.DayText", Foreground = new Color(115, 132, 153).ToBrush() });
        styles.Register("Calendar.Day", new Style { BasedOn = "Button", Padding = Insets2.Zero, Background = Color.Transparent.ToBrush() });
        styles.Register("Calendar.SelectedDay", new Style { BasedOn = "Calendar.Day", Background = new Color(33, 70, 84).ToBrush(), Border = new Color(65, 199, 223).ToBrush(), BorderThickness = 1 });
        styles.Register("Calendar.OutsideDay", new Style { BasedOn = "Calendar.Day", Foreground = new Color(115, 132, 153).ToBrush() });
        styles.Register("Calendar.Today", new Style { BasedOn = "Calendar.Day", Border = new Color(65, 199, 223).ToBrush(), BorderThickness = 1 });
        styles.Register("DatePicker", new Style { BasedOn = "Control", Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1, MinHeight = 36 });
        styles.Register("DatePicker.Editor", new Style { BasedOn = "TextBox", Background = Color.Transparent.ToBrush(), BorderThickness = 0, MinHeight = 0 });
        styles.Register(nameof(TimePicker), new Style { BasedOn = "Control", Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1, MinHeight = 36 });
        styles.Register("TimePicker.Editor", new Style { BasedOn = "TextBox", Background = Color.Transparent.ToBrush(), BorderThickness = 0, MinHeight = 0 });
        styles.Register("TimePicker.DropDown", new Style { BasedOn = "Button", Padding = Insets2.Zero, MinWidth = 0 });
        styles.Register("TimePicker.Popup", new Style { BasedOn = nameof(Popup) });
        styles.Register("TimePicker.Component", new Style { BasedOn = "NumericSpinner", MinWidth = 0 });
        styles.Register("TimePicker.Action", new Style { BasedOn = "Button", MinWidth = 64 });
        styles.Register("TimePicker.Error", new Style { BasedOn = "Label", Foreground = new Color(255, 115, 115).ToBrush() });
        styles.Register("RepeatButton", new Style { BasedOn = "Button" });
        styles.Register("NumericSpinner", new Style { BasedOn = "Control", Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1, MinHeight = 36 });
        styles.Register("NumericSpinner.Editor", new Style { BasedOn = "TextBox", Background = Color.Transparent.ToBrush(), BorderThickness = 0, MinHeight = 0 });
        styles.Register("NumericSpinner.Arrow", new Style { BasedOn = "RepeatButton", Padding = Insets2.Zero, MinHeight = 0 });
        styles.Register(nameof(ProgressBar), new Style { BasedOn = "Control", IsFocusable = false, IsHitTestVisible = false, Padding = Insets2.Zero });
        styles.Register(nameof(Separator), new Style { BasedOn = "Control", IsFocusable = false, IsHitTestVisible = false, Padding = Insets2.Zero });
        styles.Register("Spinner", new Style { BasedOn = "Control", Foreground = new Color(65, 199, 223).ToBrush(), IsHitTestVisible = false });
        styles.Register("PasswordBox", new Style { BasedOn = "TextBox" });
        styles.Register("ToolTip", new Style { BasedOn = "ContentControl", Background = new Color(36, 46, 62).ToBrush(), Border = new Color(65, 199, 223).ToBrush(), BorderThickness = 1, Padding = new Insets2(10), IsHitTestVisible = false });
        styles.Register("VirtualJoystick", new Style { BasedOn = "Control", Padding = new Insets2(8), Radius = 64, ThumbSize = new Size2(40), DeadZone = .12f, Background = Color.Transparent.ToBrush(), Border = new Color(56, 71, 92).ToBrush(), PressedBackground = new Color(65, 199, 223).ToBrush(), Foreground = new Color(157, 179, 201).ToBrush(), DisabledBackground = new Color(50, 58, 70).ToBrush() });
        styles.Register("Grid", new Style { BasedOn = "Control", Padding = Insets2.Zero });
        styles.Register("TabControl", new Style { BasedOn = "Control", Padding = Insets2.Zero });
        styles.Register("TabItem", new Style { BasedOn = "ContentControl", Padding = new Insets2(12), Background = new Color(28, 35, 48).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1, ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Stretch });
        styles.Register("TabControl.Header", new Style { BasedOn = "ToggleButton", Height = 38, Padding = new Insets2(14, 6) });
        styles.Register("DataTable", new Style { BasedOn = "ListBox", HeaderHeight = 34, Border = new Color(43, 57, 76).ToBrush(), MinHeight = 80 });
        styles.Register("ContentControl", new Style { BasedOn = "Control" });
        styles.Register(nameof(Border), new Style { BasedOn = nameof(ContentControl), ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Stretch });
        styles.Register(nameof(Hyperlink), new Style { BasedOn = "ContentControl", IsFocusable = true, Padding = Insets2.Zero, MinWidth = 0, MinHeight = 0, HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.Start, Foreground = new Color(80, 170, 255).ToBrush(), ContentHorizontalAlignment = LayoutAlignment.Start, ContentVerticalAlignment = LayoutAlignment.Center });
        styles.Register("InspectorView", new Style { BasedOn = "ContentControl", ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Start });
        styles.Register("Image", new Style { BasedOn = "Control" });
        styles["Control"].FocusedBorder = new Color(65, 199, 223).ToBrush();
        styles.Register(nameof(ToggleButtonBase), new Style { BasedOn = "Button" });
        styles.Register(nameof(ToggleButton), new Style { BasedOn = nameof(ToggleButtonBase) });
        styles.Register(nameof(ToggleSwitch), new Style { BasedOn = "ToggleButton", IsFocusable = true, MinWidth = 52, MinHeight = 44, Padding = Insets2.Zero, ContentHorizontalAlignment = LayoutAlignment.Start, Background = new Color(75, 85, 100).ToBrush(), PressedBackground = new Color(65, 199, 223).ToBrush(), DisabledBackground = new Color(50, 57, 67).ToBrush() });
        styles.Register("CheckBox", new Style { BasedOn = "ToggleButton", IsFocusable = true, Padding = Insets2.Zero, ContentHorizontalAlignment = LayoutAlignment.Start });
        styles.Register(nameof(SelectorButton), new Style { BasedOn = nameof(ToggleButtonBase) });
        styles.Register(nameof(RadioButton), new Style { BasedOn = nameof(SelectorButton), IsFocusable = true, Padding = Insets2.Zero, ContentHorizontalAlignment = LayoutAlignment.Start });
        styles.Register("Slider.Horizontal", new Style { BasedOn = "Control", IsFocusable = true, Padding = Insets2.Zero, Orientation = Orientation.Horizontal, MinHeight = 24 });
        styles.Register("Slider.Vertical", new Style { BasedOn = "Control", IsFocusable = true, Padding = Insets2.Zero, Orientation = Orientation.Vertical, MinWidth = 24 });
        styles.Register("RotationControl", new Style { BasedOn = "Control", IsFocusable = true, Padding = new Insets2(8), MinWidth = 100, MinHeight = 100, Background = new Color(17, 24, 35).ToBrush(), Border = new Color(65, 83, 105).ToBrush(), Foreground = new Color(65, 199, 223).ToBrush() });
        styles.Register(nameof(TimelineControl), new Style { BasedOn = nameof(Control), IsFocusable = true, Padding = Insets2.Zero, MinWidth = 180, MinHeight = 100 });
        styles.Register(nameof(GridSplitter), new Style { BasedOn = nameof(Control), IsFocusable = true, Padding = Insets2.Zero, BorderThickness = 0 });
        styles.Register("TextBlock", new Style { BasedOn = "Label" });
        styles.Register("Slider", new Style { BasedOn = "Slider.Horizontal" });
        styles.Register("RangeSlider.Horizontal", new Style { BasedOn = "Slider.Horizontal" });
        styles.Register("RangeSlider.Vertical", new Style { BasedOn = "Slider.Vertical" });
        styles.Register(nameof(RangeSlider), new Style { BasedOn = "RangeSlider.Horizontal" });
        styles.Register("ScrollBar.Horizontal", new Style { BasedOn = "Control", IsFocusable = true, Padding = Insets2.Zero, Orientation = Orientation.Horizontal });
        styles.Register("ScrollBar.Vertical", new Style { BasedOn = "Control", IsFocusable = true, Padding = Insets2.Zero, Orientation = Orientation.Vertical });
        styles.Register("ScrollBar", new Style { BasedOn = "ScrollBar.Vertical" });
        styles.Register("ScrollViewer", new Style { IsSwipeEnabled = true, IsMouseDragEnabled = false, SwipeThreshold = 12, BasedOn = "Panel", Padding = Insets2.Zero });
        styles.Register("TextBox", new Style { BasedOn = "Control", IsFocusable = true, Padding = new Insets2(10, 6), MinHeight = 32, Background = new Color(20, 28, 40).ToBrush(), Border = new Color(56, 71, 92).ToBrush() });
        styles.Register("ListBox", new Style { BasedOn = "Control", IsFocusable = true, Padding = new Insets2(2), Background = new Color(20, 28, 40).ToBrush() });
        styles.Register("AssetView", new Style { BasedOn = "ListBox" });
        styles.Register("AssetPickerDialog", new Style { BasedOn = "Dialog", Title = "Choose asset", Width = 720, Height = 520 });
        styles.Register("ReferencePicker", new Style { BasedOn = "ContentControl", MinHeight = 32 });
        styles.Register("ComboBox", new Style { BasedOn = "TextBox" });
        styles.Register("WrapPanel", new Style { BasedOn = "Panel", Padding = Insets2.Zero, Spacing = 8 });
        styles.Register("TiledPanel", new Style { BasedOn = "Panel", Padding = Insets2.Zero, Spacing = 8 });
        styles.Register(nameof(AdaptiveTilePanel), new Style { BasedOn = "Panel", Padding = Insets2.Zero, Spacing = 8 });
        styles.Register("MenuBar", new Style { BasedOn = "Control", IsFocusable = true, Height = 36, Padding = Insets2.Zero, Border = new Color(56, 71, 92).ToBrush() });
        styles.Register("ContextMenu", new Style { BasedOn = "Control", IsFocusable = true, Padding = new Insets2(6) });
        styles.Register(nameof(Popup), new Style { BasedOn = nameof(ContentControl), Background = new Color(28, 35, 48).ToBrush(), Border = new Color(56, 71, 92).ToBrush(), BorderThickness = 1, Padding = new Insets2(6), ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Stretch });
        styles.Register("Window", new Style { BasedOn = "ContentControl", ContentHorizontalAlignment = LayoutAlignment.Stretch, ContentVerticalAlignment = LayoutAlignment.Stretch, Width = 560, Height = 360, MinWidth = 220, MinHeight = 120, Padding = new Insets2(16), TitlebarHeight = 36 });
        styles.Register("Dialog", new Style { BasedOn = "Window" });
        styles.Register("FileDialog.ConfirmButton", new Style { BasedOn = "Button", Width = 90, Height = 32 });
        styles.Register("FileDialog.CancelButton", new Style { BasedOn = "Button", Width = 90, Height = 32 });
        styles.Register("ColorPickerDialog.ConfirmButton", new Style { BasedOn = "Button", Width = 90, Height = 32 });
        styles.Register("ColorPickerDialog.CancelButton", new Style { BasedOn = "Button", Width = 90, Height = 32 });
        styles.Register("ColorPickerDialog.PickButton", new Style { BasedOn = "Button", Width = 130, Height = 32 });
        styles.Register("MessageBox.ActionButton", new Style { BasedOn = "Button", Width = 88, Height = 32 });
        styles.Register("OpenFileDialog", new Style { BasedOn = "Dialog", Title = "Open file", Width = 640, Height = 440, MinWidth = 360, MinHeight = 260 });
        styles.Register("FolderSelectorDialog", new Style { BasedOn = "Dialog", Title = "Select folder", Width = 640, Height = 440, MinWidth = 360, MinHeight = 260 });
        styles.Register("ColorPlane", new Style { BasedOn = "Control", IsFocusable = true, Padding = Insets2.Zero });
        styles.Register("ColorPickerDialog", new Style { BasedOn = "Dialog", Title = "Choose color", Width = 600, Height = 400, MinWidth = 420, MinHeight = 320 });
        styles.Register("MessageBox", new Style { BasedOn = "Dialog", Width = 440, Height = 240, MinWidth = 280, MinHeight = 160, CanResize = false });
    }
}

using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Layouts;
using Sachssoft.Engine.Controls.Styling;
using Sachssoft.Engine.Graphics.Text;

/// <summary>Checks all tab-strip edges, axis-aware navigation, scrolling and style changes.</summary>
internal static class TabPlacementChecks
{
    /// <summary>Checks natural and equal-width/equal-height tab headers on every strip edge.</summary>
    /// <param name = "check">The assertion callback.</param>
    /// <param name = "layout">The deterministic font and layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var tabs = new TabControl
        {
            HeaderWidth = 110,
            HeaderHeight = 38
        };
        tabs.Items.Add(new TabItem { HeaderContent = "First", Content = new Button { Content = "First page" } });
        tabs.Items.Add(new TabItem { HeaderContent = "Second", Content = new Button { Content = "Second page" } });
        tabs.SelectedIndex = 0;
        using var workspace = new Workspace(tabs);
        var idle = new ControlInputFrame(new Size2(400, 300), TimeSpan.Zero);
        void Frame() => workspace.Update(idle, layout);
        Frame();
        var headers = (StackPanel)tabs.HeaderScrollViewer.Content!;
        Control firstHeader = headers.Children[0];
        check(firstHeader.Bounds.X >= tabs.HeaderScrollViewer.Bounds.X + 1 &&
            firstHeader.Bounds.Y >= tabs.HeaderScrollViewer.Bounds.Y + 1 &&
            firstHeader.Bounds.Bottom <= tabs.HeaderScrollViewer.Bounds.Bottom - 1,
            "Horizontal tab frames stay inside the header strip outline");
        check(tabs.HeaderScrollViewer.Background.ToColor() == Color.Transparent && tabs.HeaderScrollViewer.BorderThickness == 0,
            "The tab header scroll host does not draw an enclosing frame");
        CheckCaptionAlignment(check);
        CheckContentSkin(check, layout);
        int selections = 0;
        tabs.SelectionChanged += (_, _) => selections++;
        foreach (var placement in new[]
        {
            Placement.Top,
            Placement.Left,
            Placement.Bottom,
            Placement.Right
        }

        )
        {
            tabs.TabStripPlacement = placement;
            Frame();
            Bounds2 strip = tabs.HeaderScrollViewer.Bounds, page = tabs.SelectedItem!.Bounds;
            check(placement switch
            {
                Placement.Top => strip.Bottom == page.Y && strip.Y == 0 && page.Bottom == 300,
                Placement.Left => strip.Right == page.X && strip.X == 0 && page.Right == 400,
                Placement.Bottom => page.Bottom == strip.Y && page.Y == 0 && strip.Bottom == 300,
                _ => page.Right == strip.X && page.X == 0 && strip.Right == 400
            }, placement + " places the header beside, without overlapping, the page");
            bool vertical = placement is Placement.Left or Placement.Right;
            check(headers.Orientation == (vertical ? Orientation.Vertical : Orientation.Horizontal), placement + " sets the header stack orientation");
            check(vertical ? strip.Width == 110 : strip.Height == 38, placement + " uses the correct strip dimension");
            check(tabs.SelectedIndex == 0 && selections == 0 && tabs.Items[0].Workspace == workspace && tabs.Items[1].Workspace is null, "Changing placement preserves selection and page ownership");
            check(ReferenceEquals(firstHeader, headers.Children[0]), "Placement changes reuse header controls");
            var action = (Button)tabs.SelectedItem.Content!;
            Vector2 point = new(action.Bounds.X + action.Bounds.Width / 2, action.Bounds.Y + action.Bounds.Height / 2);
            workspace.Update(new ControlInputFrame(idle.Size, TimeSpan.Zero, new[] { new ControlInputEvent(ControlInputEventType.PointerDown, point), new ControlInputEvent(ControlInputEventType.PointerUp, point) }), layout);
            check(action.IsPressed, placement + " routes input into the selected page");
            Frame();
            for (int i = 0; i < 100; i++)
                Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
                Frame();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            check(bytes == 0, placement + " retains an allocation-free cached update/layout");
        }

        tabs.TabStripPlacement = Placement.Left;
        Frame();
        workspace.Focus(headers.Children[0]);
        workspace.Update(new ControlInputFrame(idle.Size, TimeSpan.Zero, new[] { new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Down) }), layout);
        check(tabs.SelectedIndex == 1, "Vertical tab headers navigate down");
        workspace.Update(new ControlInputFrame(idle.Size, TimeSpan.Zero, new[] { new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Up) }), layout);
        check(tabs.SelectedIndex == 0, "Vertical tab headers navigate up");
        var style = new Style
        {
            BasedOn = "TabControl",
            TabStripPlacement = Placement.Bottom,
            HeaderWidth = 135
        };
        workspace.Registry.Styles.Register("Test.Tabs", style);
        tabs.StyleId = "Test.Tabs";
        Frame();
        check(tabs.TabStripPlacement == Placement.Left && tabs.HeaderWidth == 110, "Local placement and width override styles");
        tabs.ResetStyleProperty(nameof(TabControl.TabStripPlacement));
        tabs.ResetStyleProperty(nameof(TabControl.HeaderWidth));
        Frame();
        check(tabs.TabStripPlacement == Placement.Bottom && tabs.HeaderWidth == 135, "Reset restores the central placement style");
        style.TabStripPlacement = Placement.Right;
        Frame();
        check(tabs.TabStripPlacement == Placement.Right && tabs.HeaderScrollViewer.Bounds.Width == 135, "Live style changes update the edge layout");
        bool rejected = false;
        try
        {
            tabs.TabStripPlacement = (Placement)99;
        }
        catch (ArgumentOutOfRangeException)
        {
            rejected = true;
        }

        check(rejected && tabs.TabStripPlacement == Placement.Right, "Invalid edges leave placement unchanged");
        var many = new TabControl
        {
            TabStripPlacement = Placement.Left,
            HeaderWidth = 100,
            ScrollBarThickness = 14
        };
        for (int i = 0; i < 16; i++)
            many.Items.Add(new TabItem { HeaderContent = "Tab " + i, Content = new TextBlock { Text = "Page " + i } });
        many.SelectedIndex = 15;
        using var scrolling = new Workspace(many);
        var small = new ControlInputFrame(new Size2(320, 160), TimeSpan.Zero);
        scrolling.Update(small, layout);
        scrolling.Update(small, layout);
        var viewer = many.HeaderScrollViewer;
        var manyHeaders = (StackPanel)viewer.Content!;
        check(viewer.VerticalScrollBar.IsVisible && !viewer.HorizontalScrollBar.IsVisible && viewer.VerticalScrollBar.Value > 0, "Side headers scroll vertically to the selected tab");
        check(viewer.Bounds.Width == 114 && viewer.ScrollBarThickness == 14, "Vertical overflow reserves the configured scrollbar thickness");
        Control last = manyHeaders.Children[15];
        check(last.Bounds.Y >= viewer.ViewportBounds.Y - .01f && last.Bounds.Bottom <= viewer.ViewportBounds.Bottom + .01f, "Selected vertical header is visible");
        many.Measure(layout, new Size2(float.PositiveInfinity, float.PositiveInfinity));
        many.Arrange(new Bounds2(0, 0, 320, 160), true);
        check(viewer.VerticalScrollBar.IsVisible && viewer.Bounds.Width == 114 && viewer.ViewportBounds.Width == 100, "Finite arrangement reserves vertical scrollbar space after unbounded measurement");
        many.TabStripPlacement = Placement.Bottom;
        scrolling.Update(small, layout);
        scrolling.Update(small, layout);
        check(viewer.HorizontalScrollBar.IsVisible && !viewer.VerticalScrollBar.IsVisible && viewer.HorizontalScrollBar.Value > 0, "Changing orientation moves overflow onto the horizontal axis");
        check(viewer.Bounds.Height == many.HeaderHeight + 14 && many.SelectedIndex == 15, "Bottom overflow retains the page and scrollbar thickness");
        last = manyHeaders.Children[15];
        check(last.Bounds.X >= viewer.ViewportBounds.X - .01f && last.Bounds.Right <= viewer.ViewportBounds.Right + .01f, "Selected horizontal header is visible after changing placement");
        many.Measure(layout, new Size2(float.PositiveInfinity, float.PositiveInfinity));
        many.Arrange(new Bounds2(0, 0, 320, 160), true);
        check(viewer.HorizontalScrollBar.IsVisible && viewer.Bounds.Height == many.HeaderHeight + 14 && viewer.ViewportBounds.Height == many.HeaderHeight, "Finite arrangement reserves horizontal scrollbar space after unbounded measurement");
        scrolling.Update(new ControlInputFrame(new Size2(500, 500), TimeSpan.Zero), layout);
        check(many.SelectedItem!.Bounds.Width == 500 && viewer.Bounds.Bottom == 500, "Viewport resize keeps bottom tabs anchored");
        CheckStretchHeaders(check, layout);
    }

    /// <summary>Checks that the page has its own frame in all bundled skins while the tab strip remains transparent.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The deterministic layout context.</param>
    private static void CheckContentSkin(Action<bool, string> check, ControlLayoutContext layout)
    {
        var tabs = new TabControl();
        var page = new TabItem { HeaderContent = "Page", Content = new TextBlock { Text = "Content" } };
        tabs.Items.Add(page);
        tabs.SelectedIndex = 0;
        using var workspace = new Workspace(tabs);
        var frame = new ControlInputFrame(new Size2(400, 300), TimeSpan.Zero);
        workspace.Update(frame, layout);
        check(page.BorderThickness == 1 && page.Background.ToColor() != Color.Transparent,
            "Unskinned pages have a procedural background and outline");

        foreach (string skinName in new[] { "Dark", "Light", "Modern", "Futuristic", "Medieval" })
        {
            string folder = System.IO.Path.Combine(AppContext.BaseDirectory, "Skins", "Sachssoft" + skinName);
            string stem = "sachssoft_" + skinName.ToLowerInvariant();
            using var manifest = System.IO.File.OpenRead(System.IO.Path.Combine(folder, stem + ".skin.xml"));
            using var atlas = System.IO.File.OpenRead(System.IO.Path.Combine(folder, stem + ".atlas.xml"));
            using var skin = ControlSkin.Read(manifest, atlas);
            var themedTabs = new TabControl();
            var themedPage = new TabItem { HeaderContent = "Page", Content = new TextBlock { Text = "Content" } };
            themedTabs.Items.Add(themedPage);
            themedTabs.SelectedIndex = 0;
            using var themedWorkspace = new Workspace(themedTabs);
            themedWorkspace.SetSkin(skin);
            themedWorkspace.Update(frame, layout);
            check(skin.Find(themedPage, "Content", "Normal", themedWorkspace.Registry.Styles, out SkinRegion? region) && region == skin["panel"],
                "The page resolves an independent content skin part: " + skinName);
            check(!skin.Find(themedTabs, "Background", "Normal", themedWorkspace.Registry.Styles, out _),
                "The tab host has no enclosing background skin part: " + skinName);
            check(themedPage.BorderThickness == 0 && themedPage.Background.ToColor() == skin.GetColor("surface") &&
                themedTabs.HeaderScrollViewer.Background.ToColor() == Color.Transparent && themedTabs.HeaderScrollViewer.BorderThickness == 0,
                "The skinned page uses one outline while the header host stays transparent: " + skinName);
        }
    }

    /// <summary>Checks that generated single-line captions retain the same text origin across different glyph heights.</summary>
    /// <param name="check">The assertion callback.</param>
    private static void CheckCaptionAlignment(Action<bool, string> check)
    {
        var tabs = new TabControl { HeaderHeight = 38 };
        tabs.Items.Add(new TabItem { HeaderContent = "Overview" });
        tabs.Items.Add(new TabItem { HeaderContent = "Registration" });
        tabs.Items.Add(new TabItem { HeaderContent = "Changelog" });
        tabs.SelectedIndex = 0;
        using var workspace = new Workspace(tabs);
        var frame = new ControlInputFrame(new Size2(600, 300), TimeSpan.Zero);

        foreach (FontRenderingMode mode in new[] { FontRenderingMode.Default, FontRenderingMode.Pixel,
            FontRenderingMode.Smooth, FontRenderingMode.Precise })
        {
            IFont font = BuiltInFonts.GetFont(BuiltInFont.Sans, 16).WithRenderingMode(mode);
            workspace.FontRenderingMode = mode;
            workspace.Update(frame, new ControlLayoutContext(font));
            TabHeaderCaption first = (TabHeaderCaption)tabs.Items[0].HeaderContentPresenter!;
            float origin = first.Bounds.Y + first.CaptionTextPosition.Y;

            foreach (TabItem item in tabs.Items)
            {
                TabHeaderCaption caption = (TabHeaderCaption)item.HeaderContentPresenter!;
                check(MathF.Abs(caption.Bounds.Y + caption.CaptionTextPosition.Y - origin) < .01f,
                    "Generated tab captions share a text origin: " + mode);
            }
        }
    }

    /// <summary>Checks finite/unbounded constraints, dynamic items, styling and allocation-free stretched headers.</summary>
    /// <param name = "check">The assertion callback.</param>
    /// <param name = "layout">The deterministic font and layout context.</param>
    private static void CheckStretchHeaders(Action<bool, string> check, ControlLayoutContext layout)
    {
        var tabs = new TabControl
        {
            HeaderWidth = 120,
            HeaderHeight = 40
        };
        tabs.Items.Add(new TabItem { HeaderContent = "A", Content = new TextBlock { Text = "First" } });
        tabs.Items.Add(new TabItem { HeaderContent = "A much longer caption", Content = new TextBlock { Text = "Second" } });
        tabs.Items.Add(new TabItem { HeaderContent = "Third", Content = new TextBlock { Text = "Third" } });
        tabs.SelectedIndex = 1;
        using var root = new Workspace(tabs);
        var idle = new ControlInputFrame(new Size2(600, 360), TimeSpan.Zero);
        void Frame() => root.Update(idle, layout);
        Frame();
        var headers = (StackPanel)tabs.HeaderScrollViewer.Content!;
        check(!tabs.StretchHeaders && headers.Children[0].Bounds.Width < headers.Children[1].Bounds.Width, "False is the default and preserves natural caption widths");
        int changes = 0;
        tabs.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TabControl.StretchHeaders))
                changes++;
        };
        tabs.StretchHeaders = true;
        tabs.StretchHeaders = true;
        Frame();
        check(changes == 1, "StretchHeaders notifies only when its effective value changes");
        foreach (Placement placement in new[]
        {
            Placement.Top,
            Placement.Bottom,
            Placement.Left,
            Placement.Right
        }

        )
        {
            tabs.TabStripPlacement = placement;
            Frame();
            bool vertical = placement is Placement.Left or Placement.Right;
            float main = vertical ? headers.Bounds.Height - headers.Padding.Vertical : headers.Bounds.Width - headers.Padding.Horizontal;
            float expected = (main - headers.Spacing * 2) / 3;
            for (int i = 0; i < headers.Children.Count; i++)
            {
                Bounds2 bounds = headers.Children[i].Bounds;
                check(MathF.Abs((vertical ? bounds.Height : bounds.Width) - expected) < .01f, placement + " gives every header an equal share of the available axis");
            }

            Bounds2 last = headers.Children[2].Bounds;
            check(MathF.Abs((vertical ? last.Bottom - headers.Bounds.Bottom + headers.Padding.Bottom : last.Right - headers.Bounds.Right + headers.Padding.Right)) < .01f, placement + " fills the strip through its final header");
            check(!tabs.HeaderScrollViewer.HorizontalScrollBar.IsVisible && !tabs.HeaderScrollViewer.VerticalScrollBar.IsVisible && tabs.SelectedIndex == 1, "Stretching clips long captions without adding scrollbars or changing selection");
            for (int i = 0; i < 100; i++)
                Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
                Frame();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            check(allocated == 0, placement + " stretches headers without steady-frame allocations: " + allocated + " bytes");
        }

        tabs.TabStripPlacement = Placement.Top;
        Frame();
        tabs.Measure(layout, new Size2(float.PositiveInfinity, float.PositiveInfinity));
        tabs.Arrange(new Bounds2(0, 0, 480, 260), true);
        check(MathF.Abs(headers.Children[0].Bounds.Width - (480 - headers.Padding.Horizontal - headers.Spacing * 2) / 3) < .01f, "Finite arrangement stretches headers after unbounded measurement");
        root.Update(new ControlInputFrame(new Size2(720, 420), TimeSpan.Zero), layout);
        check(MathF.Abs(headers.Children[0].Bounds.Width - (720 - headers.Padding.Horizontal - headers.Spacing * 2) / 3) < .01f, "Resizing recomputes the equal header extent");
        tabs.Items.Add(new TabItem { HeaderContent = "Fourth" });
        Frame();
        check(headers.Children.Count == 4 && MathF.Abs(headers.Children[0].Bounds.Width - (600 - headers.Padding.Horizontal - headers.Spacing * 3) / 4) < .01f, "Adding a page redistributes the existing header buttons");
        tabs.Items.RemoveAt(3);
        Frame();
        tabs.StretchHeaders = false;
        Frame();
        check(headers.Children[0].Bounds.Width < headers.Children[1].Bounds.Width, "Disabling stretching restores natural horizontal widths");
        tabs.TabStripPlacement = Placement.Left;
        Frame();
        check(headers.Children[0].Bounds.Height == tabs.HeaderHeight, "Disabling stretching restores configured side-header heights");
        var style = new Style
        {
            BasedOn = nameof(TabControl),
            [nameof(TabControl.StretchHeaders)] = "true"
        };
        root.Styles.Register("Test.StretchTabs", style);
        tabs.StyleId = "Test.StretchTabs";
        Frame();
        check(!tabs.StretchHeaders, "A local false overrides a true central stretch style");
        tabs.ResetStyleProperty(nameof(TabControl.StretchHeaders));
        Frame();
        check(tabs.StretchHeaders, "Reset restores the central stretch style");
        style[nameof(TabControl.StretchHeaders)] = "false";
        Frame();
        check(!tabs.StretchHeaders, "Live style edits update header sizing");
        tabs.StretchHeaders = true;
        tabs.Clear();
        Frame();
        check(headers.Children.Count == 0 && tabs.SelectedIndex == -1, "An empty stretched strip has no invalid sizes");
        tabs.Items.Add(new TabItem { HeaderContent = "Only" });
        Frame();
        check(headers.Children[0].Bounds.Height == headers.Bounds.Height - headers.Padding.Vertical, "A single side header fills the available height");
        var probe = new MeasureProbe();
        tabs.Items[0].Content = probe;
        tabs.TabStripPlacement = Placement.Top;
        tabs.Width = 900;
        Frame();
        Frame();
        int measurements = probe.Measurements;
        Frame();
        check(probe.Measurements == measurements && headers.Children[0].Bounds.Width == tabs.Bounds.Width - headers.Padding.Horizontal,
            "A constrained explicit tab width must retain cached layout after equal header arrangement");
    }
}

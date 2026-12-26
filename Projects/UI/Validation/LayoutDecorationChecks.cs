using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Layouts;
using Sachssoft.Engine.Controls.Styling;

/// <summary>Checks that pure layouts have no implicit style and retain explicit layout styles without drawing decoration.</summary>
internal static class LayoutDecorationChecks
{
    /// <summary>Checks style-free defaults, explicit styles and decoration suppression.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The deterministic layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        Control[] unstyled = [new Panel(), new Grid(), new StackPanel(), new WrapPanel(), new TiledPanel(),
            new AdaptiveTilePanel(), new EdgePanel(), new Canvas(), new VirtualStackPanel(),
            new VirtualTilePanel(), new VirtualAdaptiveTilePanel()];

        foreach (Control panel in unstyled)
        {
            using var workspace = new Workspace(panel);
            workspace.Registry.Styles.Set("Control", new Style { Padding = new Insets2(19), Background = Color.Red.ToBrush() });
            panel.EnsureStyle();
            check(panel.StandardStyleName is null && panel.Padding.Equals(Insets2.Zero) && panel.Background.ToColor() == Color.Transparent,
                "Pure layouts do not apply the Control style implicitly: " + panel.GetType().Name);
        }

        check(new WrapPanel().Spacing == 8 && new TiledPanel().Spacing == 8 && new AdaptiveTilePanel().Spacing == 8,
            "Layout spacing defaults are independent of style registration");

        Control[] panels = [new Panel(), new Grid(), new StackPanel(), new WrapPanel(), new TiledPanel(), new AdaptiveTilePanel(), new EdgePanel()];
        foreach (Control panel in panels)
        {
            using var workspace = new Workspace(panel);
            workspace.Registry.Styles.Register("Test.Layout", new Style
            {
                BasedOn = "Control",
                Padding = new Insets2(9),
                Background = Color.Red.ToBrush(),
                Border = Color.Blue.ToBrush(),
                BorderThickness = 3
            });
            panel.StyleId = "Test.Layout";
            panel.IsFocusable = true;
            workspace.Update(new ControlInputFrame(new Size2(300, 200), TimeSpan.Zero), layout);
            workspace.Focus(panel);
            check(panel.Padding.Equals(new Insets2(9)) && panel.Background.ToColor() == Color.Red && panel.BorderThickness == 3,
                "Layout properties still resolve from styles: " + panel.GetType().Name);
            check(panel.ContentBounds.X == 9 && panel.ContentBounds.Y == 9,
                "Styled padding remains part of layout: " + panel.GetType().Name);

            // With no graphics context, either decoration path would fail immediately.
            panel.Paint(null!);
            panel.PaintOverlay(null!);
            check(panel.IsFocused, "Focused layouts submit no background, border or focus drawing: " + panel.GetType().Name);
            panel.StyleId = string.Empty;
            workspace.Update(new ControlInputFrame(new Size2(300, 200), TimeSpan.Zero), layout);
            check(panel.Padding.Equals(Insets2.Zero) && panel.Background.ToColor() == Color.Transparent && panel.BorderThickness == 0,
                "Clearing an explicit style restores unstyled defaults: " + panel.GetType().Name);
        }
    }
}

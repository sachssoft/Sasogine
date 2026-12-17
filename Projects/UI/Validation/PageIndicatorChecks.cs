using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;

/// <summary>Checks standalone page indicator state, sizing, input and style metadata.</summary>
internal static class PageIndicatorChecks
{
    /// <summary>Exercises the indicator in a logical workspace.</summary>
    /// <param name="check">The validation assertion callback.</param>
    /// <param name="layout">The control layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var indicator = new PageIndicator { Width = 120, Height = 32, PageCount = 4 };
        check(indicator.SelectedIndex == 0, "A new page strip selects the first page by default");
        using var workspace = new Workspace(indicator);
        int changes = 0;
        indicator.SelectionChanged += (_, _) => changes++;
        void Frame(params ControlInputEvent[] events) => workspace.Update(new ControlInputFrame(new Size2(200, 200), TimeSpan.Zero, events), layout);
        Frame();
        Bounds2 first = indicator.GetIndicatorBounds(0), second = indicator.GetIndicatorBounds(1);
        check(first.Width == 16 && first.Height == 16 && second.Left - first.Right == 6, "Horizontal dots use their configured size and spacing");
        Vector2 click = new(second.X + second.Width / 2, second.Y + second.Height / 2);
        Frame(new ControlInputEvent(ControlInputEventType.PointerDown, click), new ControlInputEvent(ControlInputEventType.PointerUp, click));
        check(indicator.SelectedIndex == 1 && changes == 1, "Clicking a dot selects it exactly once");
        Frame(new ControlInputEvent(ControlInputEventType.PointerDown, click), new ControlInputEvent(ControlInputEventType.PointerUp, click));
        check(indicator.SelectedIndex == 1 && changes == 1, "Clicking an already-selected dot does not toggle it off");
        Frame(new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Right));
        check(indicator.SelectedIndex == 2, "Arrow keys navigate the focused page strip");
        indicator.IsInteractive = false;
        Frame();
        Frame(new ControlInputEvent(ControlInputEventType.PointerDown, click), new ControlInputEvent(ControlInputEventType.PointerUp, click));
        check(indicator.SelectedIndex == 2, "Passive indicators ignore pointer activation");
        int before = changes;
        indicator.SetPages(2, 0);
        Frame();
        check(indicator.PageCount == 2 && indicator.SelectedIndex == 0 && changes == before + 1, "Atomic updates report only the final selection");
        indicator.Orientation = Orientation.Vertical;
        indicator.Width = 32;
        indicator.Height = 20;
        Frame();
        first = indicator.GetIndicatorBounds(0);
        second = indicator.GetIndicatorBounds(1);
        check(first.Bottom <= second.Top && first.Height <= 10 && second.Bottom <= indicator.Bounds.Bottom, "Constrained vertical dots stay inside the strip");
        workspace.Registry.Styles.Register("Test.PageIndicator", new Style { BasedOn = nameof(PageIndicator), PageCount = 5, SelectedIndex = 3, IsInteractive = true });
        indicator.StyleId = "Test.PageIndicator";
        indicator.ResetStyleProperty(nameof(PageIndicator.PageCount));
        indicator.ResetStyleProperty(nameof(PageIndicator.SelectedIndex));
        indicator.ResetStyleProperty(nameof(PageIndicator.IsInteractive));
        Frame();
        check(indicator.PageCount == 5 && indicator.SelectedIndex == 3 && indicator.IsInteractive, "Style resets restore page count, selection and interactivity");
        indicator.SetPages(0, -1);
        Frame();
        check(indicator.SelectedIndex == -1 && indicator.Children.Count == 0, "Empty indicators clear selection and realized dots");
        var names = workspace.Registry.Metadata.GetProperties(typeof(PageIndicator)).Select(p => p.Name).ToHashSet();
        check(new[] { nameof(PageIndicator.PageCount), nameof(PageIndicator.SelectedIndex), nameof(PageIndicator.Orientation), nameof(PageIndicator.IndicatorSize),
            nameof(PageIndicator.IndicatorSpacing), nameof(PageIndicator.IsInteractive) }.All(names.Contains), "Generated metadata exposes the complete page indicator configuration");
    }
}

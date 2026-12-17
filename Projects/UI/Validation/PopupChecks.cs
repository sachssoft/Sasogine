using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;

/// <summary>Checks popup placement, dismissal, style metadata and overlay lifetime.</summary>
internal static class PopupChecks
{
    /// <summary>Exercises the popup in a logical workspace without a graphics device.</summary>
    /// <param name="check">The validation assertion callback.</param>
    /// <param name="layout">The control layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var anchor = new Button { Width = 40, Height = 20, HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.End, Margin = Insets2.Zero };
        var panel = new Panel { Padding = Insets2.Zero };
        panel.Add(anchor);
        using var workspace = new Workspace(panel);
        var popup = new Popup { Width = 80, Height = 50, Margin = Insets2.Zero, Content = new Panel(), CloseOnEscape = false, CloseOnOutsideClick = false };
        int opened = 0, closed = 0;
        popup.Opened += (_, _) => opened++;
        popup.Closed += (_, _) => closed++;
        void Frame(params ControlInputEvent[] events) => workspace.Update(new ControlInputFrame(new Size2(240, 160), TimeSpan.Zero, events), layout);
        Frame();
        popup.Open(anchor);
        Frame();
        check(popup.IsOpen && opened == 1 && workspace.OverlayCount == 1, "Opening commits a native workspace overlay");
        check(popup.Bounds.Bottom == anchor.Bounds.Top, "Bottom placement flips above an anchor near the viewport bottom");
        var escape = new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Escape);
        var outside = new ControlInputEvent(ControlInputEventType.PointerDown, new Vector2(220, 10));
        Frame(escape);
        Frame(outside);
        check(popup.IsOpen, "Disabled dismissal triggers leave the popup open");
        popup.CloseOnEscape = true;
        Frame(escape);
        check(!popup.IsOpen && closed == 1 && workspace.OverlayCount == 0, "Escape closes and releases the overlay");
        workspace.Registry.Styles.Register("Test.Popup", new Style { BasedOn = nameof(Popup), Placement = Placement.Right, Offset = new Vector2(4, 0), CloseOnOutsideClick = true });
        popup.StyleId = "Test.Popup";
        popup.ResetStyleProperty(nameof(Popup.CloseOnOutsideClick));
        popup.Open(anchor);
        Frame();
        check(popup.Bounds.Left == anchor.Bounds.Right + 4, "Styled placement and offset determine anchored bounds");
        Frame(outside);
        check(!popup.IsOpen && opened == 2 && closed == 2, "Styled outside dismissal closes a reopened popup");
        popup.Open(workspace, new Bounds2(999, 999, 80, 50));
        Frame();
        check(popup.Bounds.Right == 240 && popup.Bounds.Bottom == 160, "Explicit placement clamps to the workspace");
        popup.Close();
        check(!popup.IsOpen && closed == 3 && popup.Content is Panel, "Closing preserves retained content");
        var names = workspace.Registry.Metadata.GetProperties(typeof(Popup)).Select(p => p.Name).ToHashSet();
        check(names.Contains(nameof(Popup.Placement)) && names.Contains(nameof(Popup.Offset)) && names.Contains(nameof(Popup.CloseOnEscape)) &&
            names.Contains(nameof(Popup.CloseOnOutsideClick)) && !names.Contains(nameof(Popup.IsOpen)), "Generated metadata exposes only the popup's styleable properties");
    }
}

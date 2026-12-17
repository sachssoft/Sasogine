using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;
using System.Collections.ObjectModel;

/// <summary>Checks segment selection, input, data reconciliation and layout.</summary>
internal static class SegmentedControlChecks
{
    /// <summary>Exercises the segmented control without a graphics device.</summary>
    /// <param name="check">The validation assertion callback.</param>
    /// <param name="layout">The control layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var strip = new SegmentedControl { Width = 240, Height = 40, Spacing = 3 };
        var items = new ObservableCollection<string> { "One", "Two", "Three" };
        strip.ItemsSource = items;
        using var workspace = new Workspace(strip);
        void Frame(params ControlInputEvent[] events) => workspace.Update(new ControlInputFrame(new Size2(300, 240), TimeSpan.Zero, events), layout);
        Frame();
        check(strip.SelectedIndex == 0 && Equals(strip.SelectedItem, "One") && strip.ContainerFromIndex(0).IsItemSelected, "Nonempty strips select the first segment");
        Bounds2 first = strip.ContainerFromIndex(0).Bounds, second = strip.ContainerFromIndex(1).Bounds;
        check(first.Width == second.Width && second.Left - first.Right == 3, "Default segments share equal width and configured gaps");
        Vector2 click = new(second.X + second.Width / 2, second.Y + second.Height / 2);
        Frame(new ControlInputEvent(ControlInputEventType.PointerDown, click), new ControlInputEvent(ControlInputEventType.PointerUp, click));
        check(strip.SelectedIndex == 1 && Equals(strip.SelectedItem, "Two") && !strip.ContainerFromIndex(0).IsItemSelected, "Pointer activation selects exactly one segment");
        Frame(new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Right));
        check(strip.SelectedIndex == 2 && Equals(strip.SelectedItem, "Three"), "Keyboard selects the next segment");
        Control selected = strip.ContainerFromIndex(2);
        items.Move(2, 0);
        Frame();
        check(strip.SelectedIndex == 0 && ReferenceEquals(selected, strip.ContainerFromIndex(0)), "Local selection follows a retained moved presentation");
        strip.Orientation = Orientation.Vertical;
        strip.Width = 80;
        strip.Height = 180;
        Frame();
        first = strip.ContainerFromIndex(0).Bounds;
        second = strip.ContainerFromIndex(1).Bounds;
        check(first.Height == second.Height && second.Top - first.Bottom == 3, "Vertical segments share equal height");
        workspace.Registry.Styles.Register("Test.SegmentedControl", new Style { BasedOn = nameof(SegmentedControl), SelectedIndex = 1, Spacing = 8 });
        strip.StyleId = "Test.SegmentedControl";
        strip.ResetStyleProperty(nameof(SegmentedControl.SelectedIndex));
        strip.ResetStyleProperty(nameof(SegmentedControl.Spacing));
        Frame();
        check(strip.SelectedIndex == 1 && strip.Spacing == 8, "Style resets restore selection and segment spacing");
        items.Clear();
        Frame();
        check(strip.SelectedIndex == -1 && strip.SelectedItem is null, "Empty strips expose no selection");
        var names = workspace.Registry.Metadata.GetProperties(typeof(SegmentedControl)).Select(p => p.Name).ToHashSet();
        check(names.Contains(nameof(SegmentedControl.SelectedIndex)) && names.Contains(nameof(SegmentedControl.Orientation)) &&
            names.Contains(nameof(SegmentedControl.Spacing)) && !names.Contains(nameof(SegmentedControl.SelectedItem)), "Metadata exposes only styleable selection and layout settings");
    }
}

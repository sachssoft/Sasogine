using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;

/// <summary>Checks two-endpoint range selection, input, styling and metadata.</summary>
internal static class RangeSliderChecks
{
    /// <summary>Validates both slider axes in a logical workspace.</summary>
    /// <param name="check">The validation assertion callback.</param>
    /// <param name="layout">The control layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var slider = new RangeSlider { Width = 200, Height = 40, Step = 5 };
        slider.SetValues(23, 78);
        check(slider.LowerValue == 25 && slider.UpperValue == 80, "Interval endpoints snap independently");
        slider.LowerValue = 95;
        check(slider.LowerValue == 80 && slider.UpperValue == 80, "Lower thumb cannot cross the upper thumb");
        slider.SetValues(20, 40);
        slider.UpperValue = 5;
        check(slider.LowerValue == 20 && slider.UpperValue == 20, "Upper thumb cannot cross the lower thumb");
        slider.SetValues(10, 70);
        using var workspace = new Workspace(slider);
        void Frame(params ControlInputEvent[] events) => workspace.Update(new ControlInputFrame(new Size2(240, 240), TimeSpan.Zero, events), layout);
        Frame();
        Vector2 Center(Bounds2 bounds) => new(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        Vector2 lower = Center(slider.LowerThumbBounds), upper = Center(slider.UpperThumbBounds);
        check(lower.X < upper.X && lower.Y == upper.Y, "Horizontal thumbs follow endpoint order");
        Frame(new ControlInputEvent(ControlInputEventType.PointerDown, lower), new ControlInputEvent(ControlInputEventType.PointerMove, upper + new Vector2(30, 0)),
            new ControlInputEvent(ControlInputEventType.PointerUp, upper + new Vector2(30, 0)));
        check(slider.LowerValue == slider.UpperValue && slider.UpperValue == 70, "Dragging the lower thumb stops at the upper endpoint");
        Frame(new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Left));
        check(slider.LowerValue == 65 && slider.UpperValue == 70, "Keyboard adjusts the selected endpoint by at least the step");
        Frame(new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Space), new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Right));
        check(slider.LowerValue == 65 && slider.UpperValue == 75, "Space switches keyboard control to the other endpoint");
        slider.Orientation = Orientation.Vertical;
        slider.Width = 40;
        slider.Height = 200;
        Frame();
        check(slider.LowerThumbBounds.Top > slider.UpperThumbBounds.Top, "Vertical values increase upwards");
        workspace.Registry.Styles.Register("Test.RangeSlider", new Style { BasedOn = nameof(RangeSlider), LowerValue = 15, UpperValue = 85, ThumbSize = new Size2(20), TrackThickness = 6 });
        slider.StyleId = "Test.RangeSlider";
        slider.ResetStyleProperty(nameof(RangeSlider.LowerValue));
        slider.ResetStyleProperty(nameof(RangeSlider.UpperValue));
        Frame();
        check(slider.LowerValue == 15 && slider.UpperValue == 85 && slider.TrackThickness == 6, "Style resets restore both endpoints and geometry");
        var metadata = workspace.Registry.Metadata;
        var names = metadata.GetProperties(typeof(RangeSlider)).Select(p => p.Name).ToHashSet();
        check(names.Contains(nameof(RangeSlider.Minimum)) && names.Contains(nameof(RangeSlider.LowerValue)) && names.Contains(nameof(RangeSlider.UpperValue)) &&
            !names.Contains(nameof(RangeControl.Value)) && metadata.Find(typeof(RangeControlBase))?.Factory is null, "Range metadata excludes the scalar value and exposes shared bounds");
    }
}

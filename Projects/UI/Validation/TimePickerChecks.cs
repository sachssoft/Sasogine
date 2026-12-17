using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;

/// <summary>Checks validated time entry, nullable selection, popup lifecycle and generated style metadata.</summary>
internal static class TimePickerChecks
{
    /// <summary>Exercises the time picker in a logical workspace.</summary>
    /// <param name="check">The validation assertion callback.</param>
    /// <param name="layout">The control layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var picker = new TimePicker { Width = 190, Height = 36, MinimumTime = new TimeOnly(8, 0), MaximumTime = new TimeOnly(18, 0) };
        using var workspace = new Workspace(picker);
        void Frame(params ControlInputEvent[] events) => workspace.Update(new ControlInputFrame(new Size2(420, 320), TimeSpan.Zero, events), layout);
        Frame();
        int changes = 0;
        picker.SelectionChanged += (_, _) => changes++;
        check(picker.SelectedTime is null && picker.Editor.Text.Length == 0, "Empty time pickers preserve nullable selection");
        picker.Editor.Text = "12:45";
        check(picker.CommitEdit() && picker.SelectedTime == new TimeOnly(12, 45) && changes == 1, "Valid text commits the time once");
        picker.Editor.Text = "25:00";
        check(!picker.CommitEdit() && picker.Editor.HasError && picker.SelectedTime == new TimeOnly(12, 45), "Invalid times preserve the last valid selection");
        picker.Editor.Text = "19:00";
        check(!picker.CommitEdit() && picker.Editor.HasError, "Out-of-range time is rejected");
        picker.SelectedTime = new TimeOnly(10, 15, 20);
        picker.ShowSeconds = true;
        picker.MinuteIncrement = 5;
        Frame();
        check(picker.Editor.Text == "10:15:20", "Automatic format reflects optional seconds");
        picker.OpenDropDown();
        Frame();
        check(picker.IsDropDownOpen && workspace.OverlayCount == 1, "Opening uses the anchored workspace popup");
        var spinners = workspace.EnumerateControls().OfType<NumericSpinner>().ToArray();
        check(spinners.Length == 3 && spinners[1].Increment == 5, "Popup presents hours, minutes and optional seconds");
        spinners[0].Value = 11;
        spinners[1].Value = 30;
        spinners[2].Value = 5;
        workspace.EnumerateControls().OfType<Button>().Single(b => Equals(b.Content, "OK")).PerformClick();
        Frame();
        check(!picker.IsDropDownOpen && picker.SelectedTime == new TimeOnly(11, 30, 5), "Popup confirmation commits and closes");
        picker.OpenDropDown();
        Frame(new ControlInputEvent(ControlInputEventType.KeyDown, Key: Keys.Escape));
        check(!picker.IsDropDownOpen && picker.SelectedTime == new TimeOnly(11, 30, 5), "Escape dismisses without changing time");
        picker.IsReadOnly = true;
        Frame();
        picker.OpenDropDown();
        check(!picker.IsDropDownOpen && picker.Editor.IsReadOnly, "Read-only pickers prevent user selection");
        picker.IsReadOnly = false;
        picker.Editor.Text = string.Empty;
        check(picker.CommitEdit() && picker.SelectedTime is null, "Clearing text restores null selection");
        var style = new Style { BasedOn = nameof(TimePicker), SelectedTime = new TimeOnly(15, 20), TimeFormat = "h:mm tt", ShowSeconds = false };
        workspace.Registry.Styles.Register("Test.TimePicker", style);
        picker.StyleId = "Test.TimePicker";
        picker.ResetStyleProperty(nameof(TimePicker.SelectedTime));
        picker.ResetStyleProperty(nameof(TimePicker.ShowSeconds));
        Frame();
        check(picker.SelectedTime == new TimeOnly(15, 20) && picker.Editor.Text == "3:20 PM", "Style resets restore time and custom display format");
        TimeOnly exact = new TimeOnly(1, 2, 3).Add(TimeSpan.FromTicks(1234567));
        var converter = workspace.Registry.Converters;
        check(converter.Convert<TimeOnly>("Time", converter.Format("Time", exact)) == exact &&
            converter.Convert<TimeOnly?>("NullableTime", "null") is null, "Time converters preserve ticks and nullable values");
        var metadata = workspace.Registry.Metadata.GetProperties(typeof(TimePicker)).ToDictionary(p => p.Name);
        check(metadata[nameof(TimePicker.SelectedTime)].IsNullable && metadata[nameof(TimePicker.MinimumTime)].DefaultValue is TimeOnly minimum &&
            minimum == TimeOnly.MinValue && metadata[nameof(TimePicker.MaximumTime)].DefaultValue is TimeOnly maximum && maximum == TimeOnly.MaxValue,
            "Generated time metadata preserves nullable selection and exact time bounds");
    }
}

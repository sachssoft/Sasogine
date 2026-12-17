using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Demonstrates native buttons, formatted displays and passive progress indicators.</summary>
internal sealed class ControlsNativePage : StackPanel
{
    /// <summary>Creates interactive and passive control samples.</summary>
    public ControlsNativePage()
    {
        Padding = new Insets2(20);
        Spacing = 12;
        Add(new Label { Text = "Buttons" });
        var buttons = new WrapPanel { Spacing = 12 };
        Add(buttons);
        var status = new TextBlock { Text = "Ready." };
        var button = new Button { Content = "Click", Width = 140, Height = 36 };
        button.Clicked += (_, _) => status.Text = "Button clicked.";
        buttons.Add(button);
        var repeat = new RepeatButton { Content = "Hold", Width = 140, Height = 36 };
        int count = 0;
        repeat.Clicked += (_, _) => status.Text = $"Repeat count: {++count}";
        buttons.Add(repeat);
        buttons.Add(new ToggleSwitch { Content = "Enabled", IsChecked = true, Width = 180, Height = 36 });
        buttons.Add(new ToggleSwitch { Content = "Mixed", IsThreeState = true, IsChecked = null, Width = 180, Height = 36 });
        Add(status);
        Add(new Separator { Orientation = Orientation.Horizontal });

        Add(new Label { Text = "Progress" });
        var progress = new ProgressBar { Minimum = 0, Maximum = 100, Value = 65, ShowPercentage = true, Width = 320, Height = 28 };
        var slider = new Slider { Minimum = 0, Maximum = 100, Value = 65, Width = 320, Height = 32 };
        slider.ValueChanged += (_, _) => progress.Value = slider.Value;
        Add(slider);
        Add(progress);
        Add(new ProgressBar { Mode = ProgressBarMode.Indeterminate, Width = 320, Height = 28 });
        Add(new Separator { Orientation = Orientation.Horizontal });

        Add(new Label { Text = "Icon and value" });
        Add(new IconValueDisplay { Icon = new Image { Region = "icon_folder_open", Width = 24, Height = 24 }, Value = 12500, ValueFormat = "N0", Width = 240, Height = 40 });
        var link = new Hyperlink { Content = "Activate hyperlink", NavigateUri = new Uri("https://sachssoft.com"), Height = 32 };
        link.NavigateRequested += (_, _) => status.Text = $"Navigation requested: {link.NavigateUri}";
        Add(link);
        Add(new ValueBar { Minimum = 0, Maximum = 100, Value = 40, Width = 320, Height = 32 });
        Add(new RotationControl { AngleDegrees = 45, Width = 100, Height = 100 });
        Add(new Header { HeaderContent = "Header", Content = new TextBlock { Text = "Always visible content" } });
        Add(new Border { Padding = new Insets2(12), Content = new TextBlock { Text = "Border with content" }, Width = 320 });
    }
}

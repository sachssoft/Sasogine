using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Compares native control states and local style overrides.</summary>
internal sealed class ControlsStylingPage : StackPanel
{
    /// <summary>Creates interactive, disabled, selected and validation state samples.</summary>
    public ControlsStylingPage()
    {
        Padding = new Insets2(20);
        Spacing = 10;
        Add(new Label { Text = "Buttons - hover, press and keyboard focus" });
        var buttons = new WrapPanel { Spacing = 8 };
        buttons.Add(new Button { Content = "Default", Width = 160, Height = 36 });
        buttons.Add(new Button { Content = "Disabled", IsEnabled = false, Width = 160, Height = 36 });
        buttons.Add(new Button { Content = "Local text color", Foreground = Color.Gold.ToBrush(), Width = 160, Height = 36 });
        Add(buttons);
        Add(new Separator());

        Add(new Label { Text = "Selection states" });
        var selection = new WrapPanel { Spacing = 12 };
        selection.Add(new CheckBox { Content = "Unchecked", IsChecked = false });
        selection.Add(new CheckBox { Content = "Checked", IsChecked = true });
        selection.Add(new CheckBox { Content = "Mixed", IsThreeState = true, IsChecked = null });
        selection.Add(new CheckBox { Content = "Disabled", IsChecked = true, IsEnabled = false });
        Add(selection);
        var switches = new WrapPanel { Spacing = 12 };
        switches.Add(new ToggleSwitch { Content = "Off", IsChecked = false, Width = 140 });
        switches.Add(new ToggleSwitch { Content = "On", IsChecked = true, Width = 140 });
        switches.Add(new ToggleSwitch { Content = "Disabled", IsChecked = true, IsEnabled = false, Width = 140 });
        Add(switches);
        Add(new Separator());

        Add(new Label { Text = "Text input states" });
        var inputs = new WrapPanel { Spacing = 8 };
        inputs.Add(new TextBox { Placeholder = "Empty", Width = 180, Height = 36 });
        inputs.Add(new TextBox { Text = "Read only", IsReadOnly = true, Width = 180, Height = 36 });
        inputs.Add(new TextBox { Text = "Invalid value", HasError = true, Width = 180, Height = 36 });
        inputs.Add(new TextBox { Text = "Disabled", IsEnabled = false, Width = 180, Height = 36 });
        Add(inputs);
        Add(new Separator());

        Add(new Label { Text = "Skin scaling and local padding" });
        var sizes = new WrapPanel { Spacing = 8 };
        sizes.Add(new Button { Content = "Compact", Width = 100, Height = 28 });
        sizes.Add(new Button { Content = "Standard", Width = 160, Height = 36 });
        sizes.Add(new Button { Content = "Large", Width = 240, Height = 64, Padding = new Insets2(16) });
        Add(sizes);
    }
}

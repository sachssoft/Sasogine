using Microsoft.Xna.Framework;
using Sachssoft.Engine.Controls.Inspection;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Demonstrates grouped property editing and explicit typed bindings.</summary>
internal sealed class ControlsInspectorPage : Grid
{
    /// <summary>Creates an inspector with a live summary of edited values.</summary>
    public ControlsInspectorPage()
    {
        Padding = new Insets2(16);
        Spacing = 16;
        Columns.Add(new GridColumn { Width = GridLength.Proportion() });
        Columns.Add(new GridColumn { Width = GridLength.Proportion() });

        string name = "Player";
        bool enabled = true;
        Vector2 position = new(120, 240), scale = Vector2.One;
        float rotation = 45;
        Color color = Color.CornflowerBlue;
        var summary = new TextBlock { WrapText = true };
        void Refresh() => summary.Text = $"Name: {name}\nEnabled: {enabled}\nPosition: {position}\nScale: {scale}\nRotation: {rotation:0} degrees\nColor: {color}";

        var inspector = new InspectorView();
        var general = inspector.AddGroup("General").Fields;
        general.AddText("Name", () => name, value => { name = value; Refresh(); });
        general.AddBoolean("Enabled", () => enabled, value => { enabled = value; Refresh(); });
        var transform = inspector.AddGroup("Transform").Fields;
        var positionEditor = transform.AddVector2("Position", () => position, value => { position = value; Refresh(); }, -1000, 1000, 1);
        var scaleEditor = transform.AddVector2("Scale", () => scale, value => { scale = value; Refresh(); }, .1f, 10, .1f);
        transform.AddSingle("Rotation", () => rotation, value => { rotation = value; Refresh(); }, -180, 180);
        transform.SetDefault(positionEditor, Vector2.Zero);
        transform.SetDefault(scaleEditor, Vector2.One);
        var appearance = inspector.AddGroup("Appearance").Fields;
        appearance.AddColor("Color", () => color, value => { color = value; Refresh(); });

        var panel = new StackPanel { Spacing = 8 };
        var menus = new CheckBox { Content = "Show property menus", IsChecked = true };
        menus.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CheckBox.IsChecked))
                inspector.ShowPropertyMenus = menus.IsChecked == true;
        };
        panel.Add(menus);
        panel.Add(new Label { Text = "Live property values" });
        panel.Add(summary);
        Refresh();

        var scroll = new ScrollViewer { Content = inspector, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden };
        Children.Add(scroll);
        Cells.Put(scroll);
        Children.Add(panel);
        Cells.Put(panel, column: 1);
    }
}

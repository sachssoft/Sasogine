using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Demonstrates editable canvas items, edge alignment and resizable grid panes.</summary>
internal sealed class ControlsCanvasPage : Grid
{
    /// <summary>Creates an editable canvas beside a resizable information pane.</summary>
    public ControlsCanvasPage()
    {
        Padding = new Insets2(16);
        Spacing = 8;
        Rows.Add(new GridRow { Height = new GridLength(40) });
        Rows.Add(new GridRow { Height = GridLength.Proportion() });
        Columns.Add(new GridColumn { Width = GridLength.Proportion() });
        Columns.Add(new GridColumn { Width = new GridLength(10) });
        Columns.Add(new GridColumn { Width = new GridLength(260) });

        var edges = new EdgePanel { Spacing = 8 };
        var reset = new Button { Content = "Reset", Width = 100, Height = 32 };
        edges.Put(new Label { Text = "Editable canvas" });
        edges.Put(reset, PanelEdge.End);
        Children.Add(edges);
        Cells.Put(edges, 0, 0, columnSpan: 3);

        var canvas = new Canvas();
        var first = new CanvasItem { Position = new Point2(40, 50), Size = new Size2(120, 80), Content = new Border { Background = Color.SteelBlue.ToBrush(), Content = new TextBlock { Text = "Item A" } } };
        var second = new CanvasItem { Position = new Point2(200, 150), Size = new Size2(140, 90), Content = new Border { Background = Color.SeaGreen.ToBrush(), Content = new TextBlock { Text = "Item B" } } };
        canvas.Add(first);
        canvas.Add(second);
        reset.Clicked += (_, _) =>
        {
            first.Position = new Point2(40, 50);
            second.Position = new Point2(200, 150);
            first.Size = new Size2(120, 80);
            second.Size = new Size2(140, 90);
            first.Scale = second.Scale = Vector2.One;
            first.Rotation = second.Rotation = 0;
            first.RotationPivot = second.RotationPivot = new Point2(.5f, .5f);
        };
        Children.Add(canvas);
        Cells.Put(canvas, 1, 0);
        var splitter = new GridSplitter { Orientation = Orientation.Horizontal };
        Children.Add(splitter);
        Cells.Put(splitter, 1, 1);
        var info = new StackPanel { Spacing = 8 };
        info.Add(new Label { Text = "Canvas gestures" });
        info.Add(new TextBlock { Text = "Drag to move. Use handles to resize, rotate or change the pivot. Alt-drag to scale. Shift snaps rotation or preserves proportions. Escape cancels a gesture.", WrapText = true });
        info.Add(new Label { Text = "GridSplitter" });
        info.Add(new TextBlock { Text = "Drag the divider to resize both panes.", WrapText = true });
        Children.Add(info);
        Cells.Put(info, 1, 2);
    }
}

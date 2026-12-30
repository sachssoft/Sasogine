using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Layouts;

namespace Sachssoft.Engine.Controls.Benchmarks;
/// <summary>Exercises the current Sasogine Controls API without modifying the library.</summary>
internal sealed class SasogineTree : IBenchmarkTree
{
    private readonly ControlInputFrame _frame = new(new Size2(1200, 800), TimeSpan.FromSeconds(1d / 60));
    private readonly TreeSpec _spec;
    private readonly Workspace _root;
    private readonly Button[] _buttons;
    private readonly ControlLayoutContext _layout;
    private readonly ControlDrawContext _draw;
    /// <summary>Builds a Sasogine tree with direct properties and automatic root registration.</summary>
    public SasogineTree(TreeSpec spec, SharedFont font, ControlDrawContext draw, string library)
    {
        Library = library;
        _spec = spec;
        _draw = draw;
        _layout = new ControlLayoutContext(font);
        var page = new StackPanel
        {
            Padding = Insets2.Zero,
            Margin = Insets2.Zero,
            Spacing = 0,
            Background = Color.Transparent.ToBrush()
        };
        _buttons = new Button[spec.Count];
        for (int row = 0; row < spec.Rows; row++)
        {
            var line = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Height = spec.CellHeight,
                Padding = Insets2.Zero,
                Margin = Insets2.Zero,
                Spacing = 2,
                Background = Color.Transparent.ToBrush()
            };
            for (int column = 0; column < spec.Columns; column++)
            {
                var text = new TextBlock
                {
                    Text = "UI",
                    Foreground = Color.White.ToBrush(),
                    Padding = Insets2.Zero,
                    Margin = Insets2.Zero,
                    Background = Color.Transparent.ToBrush(),
                    HorizontalAlignment = LayoutAlignment.Center,
                    VerticalAlignment = LayoutAlignment.Center
                };
                var button = new Button
                {
                    Content = text,
                    Width = spec.CellWidth - 2,
                    Height = spec.CellHeight - 2,
                    MinWidth = 0,
                    MinHeight = 0,
                    Padding = Insets2.Zero,
                    Margin = Insets2.Zero,
                    BorderThickness = 0,
                    Background = new Color(35, 49, 66).ToBrush(),
                    HoverBackground = new Color(35, 49, 66).ToBrush(),
                    PressedBackground = new Color(35, 49, 66).ToBrush(),
                    FocusedBorder = Color.Transparent.ToBrush()
                };
                line.Add(button);
                _buttons[row * spec.Columns + column] = button;
            }

            page.Add(line);
        }

        _root = new Workspace(page);
    }

    /// <summary>Gets the library name used in result rows.</summary>
    public string Library { get; }

    /// <summary>Prepares layout outside the measured interval.</summary>
    public void Prepare() => Update();
    /// <summary>Processes one idle UI frame using persistent layout caches.</summary>
    public void Update() => _root.Update(_frame, _layout);
    /// <summary>Renders the already arranged tree.</summary>
    public void Draw() => _root.Draw(_draw);
    /// <summary>Checks that every button occupies the expected visible cell.</summary>
    /// <inheritdoc/>
    public void Resize(bool alternate)
    {
        foreach (var button in _buttons)
            button.Width = _spec.CellWidth - (alternate ? 3 : 2);
    }

    /// <inheritdoc/>
    public void ChangeText(bool alternate)
    {
        foreach (var button in _buttons)
            ((TextBlock)button.Content!).Text = alternate ? "OK" : "UI";
    }
    public void Verify()
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            var b = _buttons[i].Bounds;
            if (b.X != (i % _spec.Columns) * _spec.CellWidth || b.Y != (i / _spec.Columns) * _spec.CellHeight || b.Width != _spec.CellWidth - 2 || b.Height != _spec.CellHeight - 2)
                throw new InvalidOperationException($"Sasogine geometry differs at button {i}: {b}");
        }
    }

    /// <summary>Detaches the tree and releases its owned resources.</summary>
    public void Dispose() => _root.Dispose();
}

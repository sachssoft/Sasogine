using Microsoft.Xna.Framework;
using Gum.Forms.Controls;
using GumButton = global::Gum.Forms.Controls.Button;
using GumStackPanel = global::Gum.Forms.Controls.StackPanel;

namespace Sachssoft.Engine.Controls.Benchmarks;

/// <summary>Exercises Gum Forms through its native controls and renderer.</summary>
internal sealed class GumTree : IBenchmarkTree
{
    private readonly TreeSpec _spec;
    private readonly GumStackPanel _page;
    private readonly GumButton[] _buttons;
    private readonly GameTime _time = new();
    private bool _attached;

    /// <summary>Creates a retained tree with equivalent button counts and cell dimensions.</summary>
    public GumTree(TreeSpec spec)
    {
        _spec = spec;
        _page = new GumStackPanel { Width = 1200, Height = 800, Spacing = 0 };
        _buttons = new GumButton[spec.Count];
        _page.Visual.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
        _page.Visual.HeightUnits = Gum.DataTypes.DimensionUnitType.Absolute;

        _page.Visual.SuspendLayout(true);

        for (int row = 0; row < spec.Rows; row++)
        {
            var line = new GumStackPanel
            {
                Width = 1200,
                Height = spec.CellHeight,
                Spacing = 2,
                Orientation = Gum.Forms.Controls.Orientation.Horizontal
            };

            line.Visual.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
            line.Visual.HeightUnits = Gum.DataTypes.DimensionUnitType.Absolute;
            line.Visual.SuspendLayout(true);

            for (int column = 0; column < spec.Columns; column++)
            {
                var button = new GumButton
                {
                    Text = "UI",
                    Width = spec.CellWidth - 2,
                    Height = spec.CellHeight - 2
                };

                button.Visual.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
                button.Visual.HeightUnits = Gum.DataTypes.DimensionUnitType.Absolute;
                line.AddChild(button);
                _buttons[row * spec.Columns + column] = button;
            }

            line.Visual.ResumeLayout(true);
            _page.AddChild(line);
        }

        _page.Visual.ResumeLayout(true);
    }

    /// <inheritdoc/>
    public string Library => "Gum";

    /// <inheritdoc/>
    public void Prepare()
    {
        if (!_attached)
        {
            _page.AddToRoot();
            _attached = true;
        }

        _page.Visual.UpdateLayout();
    }

    /// <inheritdoc/>
    public void Update()
    {
        _time.ElapsedGameTime = TimeSpan.FromSeconds(1d / 60);
        _time.TotalGameTime += _time.ElapsedGameTime;
        Gum.GumService.Default.Update(_time);
    }

    /// <inheritdoc/>
    public void Draw() => Gum.GumService.Default.Draw();

    /// <inheritdoc/>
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
            button.Text = alternate ? "OK" : "UI";
    }
    public void Verify()
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            var button = _buttons[i];
            float x = (i % _spec.Columns) * _spec.CellWidth;
            float y = (i / _spec.Columns) * _spec.CellHeight;

            if (Math.Abs(button.AbsoluteLeft - x) > 0.1f ||
                Math.Abs(button.AbsoluteTop - y) > 0.1f ||
                Math.Abs(button.ActualWidth - (_spec.CellWidth - 2)) > 0.1f ||
                Math.Abs(button.ActualHeight - (_spec.CellHeight - 2)) > 0.1f)
                throw new InvalidOperationException(
                    $"Gum geometry differs at button {i}: " +
                    $"{button.AbsoluteLeft}, {button.AbsoluteTop}, " +
                    $"{button.ActualWidth}, {button.ActualHeight}");
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_attached)
        {
            _page.RemoveFromRoot();
            _attached = false;
        }
    }
}
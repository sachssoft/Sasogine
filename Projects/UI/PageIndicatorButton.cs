using Sachssoft.Engine.Controls.Brushes;
using System;
using Sachssoft.Engine.Controls.Drawing;

namespace Sachssoft.Engine.Controls;

/// <summary>Draws a small page indicator without inheriting a full toggle-button background.</summary>
internal sealed class PageIndicatorButton : ToggleButton
{
    /// <summary>Caches circle scanlines in local coordinates until the arranged size changes.</summary>
    private Bounds2[] _scanLines = Array.Empty<Bounds2>();

    /// <summary>Stores the height used for the cached circle geometry.</summary>
    private float _circleHeight = -1;

    /// <summary>Stores the width used for the cached circle geometry.</summary>
    private float _circleWidth = -1;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "PageIndicator.Dot";

    /// <summary>Keeps selection under the owning indicator's control instead of toggling it locally.</summary>
    protected override void ChangeCheckedState()
    {
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        base.ArrangeOverride(bounds);
        if (_circleWidth == Bounds.Width && _circleHeight == Bounds.Height)
            return;
        _circleWidth = Bounds.Width;
        _circleHeight = Bounds.Height;
        float side = MathF.Min(Bounds.Width, Bounds.Height);
        float diameter = MathF.Max(0, side - MathF.Min(4, side / 4));
        int count = (int)MathF.Ceiling(diameter);
        _scanLines = new Bounds2[count];
        float radius = diameter / 2;
        float top = (Bounds.Height - diameter) / 2;
        for (int i = 0; i < count; i++)
        {
            float height = MathF.Min(1, diameter - i);
            float y = i + height / 2 - radius;
            float half = MathF.Sqrt(MathF.Max(0, radius * radius - y * y));
            _scanLines[i] = new Bounds2(Bounds.Width / 2 - half, top + i, half * 2, height);
        }
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        bool available = IsAvailable();
        string state = IsChecked == true ? !available ? "Checked.Disabled" : IsHovered ? "Checked.Hover" : "Checked.Normal" : !available ? "Unchecked.Disabled" : IsHovered ? "Unchecked.Hover" : "Unchecked.Normal";
        if (context.DrawSkinPart(this, "Indicator", LocalBounds, state))
            return;
        Brush brush = !available ? DisabledForeground : IsChecked == true ? PressedBackground : Foreground;
        float opacity = available && IsChecked != true && !IsHovered ? .45f : 1f;

        foreach (Bounds2 line in _scanLines)
            context.FillRectangle(line, brush, opacity);
    }
}

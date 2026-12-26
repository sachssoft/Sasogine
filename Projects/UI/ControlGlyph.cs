using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using System;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// Small atlas-backed arrow or vector date and time icon, usable as button content.
/// </summary>
internal sealed class ControlGlyph : Control
{
    private readonly ControlGlyphKind _kind;
    internal ControlGlyph(ControlGlyphKind kind) : base()
    {
        _kind = kind;
        Width = Height = 14;
        IsHitTestVisible = false;
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available) => new(MathF.Min(14, available.Width), MathF.Min(14, available.Height));

    /// <inheritdoc/>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        if (_kind is ControlGlyphKind.Calendar or ControlGlyphKind.Clock)
            return;

        bool vertical = _kind is ControlGlyphKind.Up or ControlGlyphKind.Down;
        bool end = _kind is ControlGlyphKind.Down or ControlGlyphKind.Right;
        CollectSkinStyleBrushes(vertical ? "ScrollBar.Vertical" : "ScrollBar.Horizontal", brushes,
            end ? "IncreaseGlyph" : "DecreaseGlyph");
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        var b = new Bounds2(0, 0, Bounds.Width, Bounds.Height);
        Vector2 c = new(b.Width / 2, b.Height / 2);
        float r = MathF.Max(1, MathF.Min(b.Width, b.Height) / 2 - 2);
        Brush color = IsAvailable() ? ConfigForeground : ConfigDisabledForeground;
        if (_kind == ControlGlyphKind.Calendar)
        {
            context.StrokeRectangle(new Bounds2(c.X - r, c.Y - r, r * 2, r * 2), color, 1);
            context.DrawLine(new Vector2(c.X - r, c.Y - r + 3), new Vector2(c.X + r, c.Y - r + 3), color);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 3; x++)
                    context.FillRectangle(new Bounds2(c.X - r + 2 + x * 3, c.Y - r + 5 + y * 3, 1, 1), color);
            return;
        }

        if (_kind == ControlGlyphKind.Clock)
        {
            Vector2 previous = new(c.X + r, c.Y);
            for (int i = 1; i <= 16; i++)
            {
                float angle = MathF.Tau * i / 16;
                Vector2 next = c + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * r;
                context.DrawLine(previous, next, color);
                previous = next;
            }
            context.DrawLine(c, new Vector2(c.X, c.Y - r * .7f), color);
            context.DrawLine(c, new Vector2(c.X + r * .6f, c.Y), color);
            return;
        }

        bool vertical = _kind is ControlGlyphKind.Up or ControlGlyphKind.Down;
        bool end = _kind is ControlGlyphKind.Down or ControlGlyphKind.Right;
        if ((IsAvailable() || ConfigDisabledForeground.TryGetColor(out _)) && context.DrawSkinStylePart(vertical ? "ScrollBar.Vertical" : "ScrollBar.Horizontal", end ? "IncreaseGlyph" : "DecreaseGlyph", b, "Normal", IsAvailable() ? Color.White : ConfigDisabledForeground.ToColor()))
            return;
        DrawArrow(context, b, vertical, end, color);
    }

    /// <summary>Draws the native two-line arrow when an atlas glyph is unavailable or cannot be tinted.</summary>
    /// <param name="context">The active drawing context.</param>
    /// <param name="bounds">The destination in control-local coordinates.</param>
    /// <param name="vertical">Whether the arrow points along the vertical axis.</param>
    /// <param name="end">Whether the arrow points toward the end of the axis.</param>
    /// <param name="brush">The effective foreground brush.</param>
    internal static void DrawArrow(ControlDrawContext context, Bounds2 bounds, bool vertical, bool end, Brush brush)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;
        Vector2 c = new(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        float r = MathF.Max(1, MathF.Min(bounds.Width, bounds.Height) / 2 - 2);
        Vector2 tip = vertical ? new(c.X, c.Y + (end ? r : -r)) : new(c.X + (end ? r : -r), c.Y);
        Vector2 a = vertical ? new(c.X - r, c.Y + (end ? -r : r)) : new(c.X + (end ? -r : r), c.Y - r);
        Vector2 d = vertical ? new(c.X + r, a.Y) : new(a.X, c.Y + r);
        context.DrawLine(a, tip, brush, 1.5f);
        context.DrawLine(tip, d, brush, 1.5f);
    }

    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
    }
}

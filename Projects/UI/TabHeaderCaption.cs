using Microsoft.Xna.Framework;
using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

/// <summary>Centers generated tab captions against a shared font line height rather than text-specific height.</summary>
internal sealed class TabHeaderCaption : TextBlock
{
    /// <summary>Stores the difference between measured text height and the reference line height.</summary>
    private float _heightDifference;

    /// <summary>Gets the arranged text origin for layout validation.</summary>
    internal Vector2 CaptionTextPosition => TextPosition;

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        Size2 measured = base.MeasureOverride(context, available);
        _heightDifference = 0;

        if (DisplayText.Length == 0 || DisplayText.IndexOf('\n') >= 0)
            return measured;

        float lineHeight = GetFont(context).Measure("Mg").Height;
        ValidateSize(new Size2(measured.Width, lineHeight), false);
        _heightDifference = measured.Height - lineHeight;
        return new Size2(measured.Width, lineHeight);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 contentBounds)
    {
        // Preserve the TextBlock layout but center its origin against the reference line height.
        base.ArrangeOverride(new Bounds2(contentBounds.X, contentBounds.Y, contentBounds.Width,
            MathF.Max(0, contentBounds.Height + _heightDifference)));
    }
}

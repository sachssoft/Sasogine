using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Drawing;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Decorates a single content presenter with a background, optional skin frame and an inner rectangular border.
/// </summary>
/// <remarks>
/// Content stretches by default. Padding reserves space for the skin artwork; BorderThickness additionally reserves
/// space for a solid inner outline. Skin regions use the central renderer and its configured region mode.
/// </remarks>
public partial class Border : ContentControl
{

    /// <inheritdoc/>
    internal override Bounds2 ContentBounds
    {
        get
        {
            Bounds2 bounds = base.ContentBounds;
            float x = MathF.Min(BorderThickness, bounds.Width / 2f);
            float y = MathF.Min(BorderThickness, bounds.Height / 2f);
            return new Bounds2(bounds.X + x, bounds.Y + y, bounds.Width - 2f * x, bounds.Height - 2f * y);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Border);

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        float thickness = BorderThickness * 2f;
        Size2 desired = base.MeasureOverride(context, new Size2(MathF.Max(0, available.Width - thickness), MathF.Max(0, available.Height - thickness)));
        return new Size2(desired.Width + thickness, desired.Height + thickness);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        context.DrawSkinPart(this, "Frame", LocalBounds);
    }
}

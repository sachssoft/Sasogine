using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

/// <summary>Arranges a segmented control's visible items into equal nonoverlapping slots.</summary>
internal sealed class SegmentPanel : ContainerControl
{
    /// <summary>Stores the strip supplying orientation and spacing.</summary>
    private readonly SegmentedControl _owner;

    /// <summary>Initializes an empty panel owned by a segmented control.</summary>
    /// <param name="owner">The strip that supplies layout settings.</param>
    internal SegmentPanel(SegmentedControl owner)
    {
        _owner = owner;
        Padding = Insets2.Zero;
    }

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (!float.IsFinite(_owner.Spacing) || _owner.Spacing < 0 || _owner.Orientation is not (Orientation.Horizontal or Orientation.Vertical))
            throw new InvalidOperationException("Invalid segment layout.");
        bool horizontal = _owner.Orientation == Orientation.Horizontal;
        float main = 0, cross = 0;
        int count = 0;
        foreach (Control child in Children)
        {
            child.Measure(context, horizontal ? new Size2(float.PositiveInfinity, available.Height) : new Size2(available.Width, float.PositiveInfinity));
            if (!child.IsVisible)
                continue;
            main = MathF.Max(main, horizontal ? child.DesiredSize.Width : child.DesiredSize.Height);
            cross = MathF.Max(cross, horizontal ? child.DesiredSize.Height : child.DesiredSize.Width);
            count++;
        }
        if (count == 0)
            return Size2.Zero;

        float limit = horizontal ? available.Width : available.Height;
        float desired = MathF.Min(limit, main * count + _owner.Spacing * (count - 1));
        float gap = Gap(desired, count);
        float extent = MathF.Max(0, (desired - gap * (count - 1)) / count);
        if (extent < main)
        {
            cross = 0;
            foreach (Control child in Children)
            {
                if (!child.IsVisible)
                    continue;
                child.Measure(context, horizontal ? new Size2(extent, available.Height) : new Size2(available.Width, extent));
                cross = MathF.Max(cross, horizontal ? child.DesiredSize.Height : child.DesiredSize.Width);
            }
        }

        return horizontal ? new Size2(desired, cross) : new Size2(cross, desired);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        bool horizontal = _owner.Orientation == Orientation.Horizontal;
        int count = 0;
        foreach (Control child in Children)
            if (child.IsVisible)
                count++;
        float length = horizontal ? bounds.Width : bounds.Height;
        float gap = Gap(length, count);
        float extent = count == 0 ? 0 : MathF.Max(0, (length - gap * (count - 1)) / count);
        int index = 0;
        foreach (Control child in Children)
        {
            if (!child.IsVisible)
            {
                child.Arrange(Bounds2.Zero);
                continue;
            }
            float offset = index * (extent + gap);
            float size = index == count - 1 ? MathF.Max(0, length - offset) : extent;
            child.Arrange(horizontal ? new Bounds2(bounds.X + offset, bounds.Y, size, bounds.Height) : new Bounds2(bounds.X, bounds.Y + offset, bounds.Width, size), true);
            index++;
        }
    }

    /// <summary>Clamps the gap so that even very small strips produce valid slots.</summary>
    /// <param name="length">The available finite main-axis length.</param>
    /// <param name="count">The visible segment count.</param>
    /// <returns>The effective gap.</returns>
    private float Gap(float length, int count) => count < 2 ? 0 : MathF.Min(_owner.Spacing, length / (count - 1));
}

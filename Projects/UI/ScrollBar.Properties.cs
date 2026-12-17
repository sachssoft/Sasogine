using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

public sealed partial class ScrollBar
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "ScrollBar";

    /// <summary>Gets whether this automatic scrollbar overlays its viewport on mouse hover.</summary>
    internal bool UsesHoverOverlay => Workspace?.ShowScrollBarsOnMouseHover == true && (Parent switch
    {
        ScrollViewer viewer when ReferenceEquals(this, viewer.HorizontalScrollBar) =>
            viewer.HorizontalScrollBarVisibility == ScrollBarVisibility.Auto,
        ScrollViewer viewer when ReferenceEquals(this, viewer.VerticalScrollBar) =>
            viewer.VerticalScrollBarVisibility == ScrollBarVisibility.Auto,
        ListBox => true,
        _ => false
    });

    /// <summary>Gets whether the scrollbar artwork is visible for the current pointer.</summary>
    /// <remarks>Custom artwork can use this property to match the native scrollbar.</remarks>
    public bool IsPresentationVisible
    {
        get
        {
            if (!IsVisible)
                return false;

            if (!UsesHoverOverlay || Workspace is not { } workspace)
                return true;

            return (workspace.HasMouseHover && Parent?.IsPointerOver == true) || ReferenceEquals(workspace.CapturedControl, this);
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative visible extent in the same units as the scroll range.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float ViewportSize
    {
        get => ConfigViewportSize;
        set => ConfigViewportSize = value;
    }

    /// <summary>Gets the content length along the scrollbar orientation.</summary>
    private float AxisLength => Orientation == Orientation.Horizontal ? ContentBounds.Width : ContentBounds.Height;

    /// <summary>Gets the extent reserved for each arrow button, limited to half the available length.</summary>
    private float Arrow => MathF.Min(ConfigScrollBarThickness, AxisLength / 2);

    /// <summary>Gets the nonnegative length of the track between the arrow buttons.</summary>
    private float TrackLength => MathF.Max(0, AxisLength - 2 * Arrow);

    /// <summary>Gets the thumb length proportional to the viewport size and constrained by the minimum extent and track length.</summary>
    private float ThumbLength
    {
        get
        {
            double range = (double)Maximum - Minimum;
            float ratio = range + ViewportSize <= 0 ? 1 : (float)(ViewportSize / (range + ViewportSize));
            return Math.Clamp(TrackLength * ratio, MathF.Min(ConfigMinimumThumbExtent, TrackLength), TrackLength);
        }
    }

    /// <summary>Gets the thumb offset along the scrollbar axis, including the leading arrow.</summary>
    private float ThumbStart => Arrow + (TrackLength - ThumbLength) * Fraction;

    /// <summary>
    /// Gets the current thumb bounds in workspace coordinates.
    /// </summary>
    public Bounds2 ThumbBounds => AxisRect(ThumbStart, ThumbLength, true);

    /// <summary>Gets or sets the viewport size stored in the style property.</summary>
    internal float ConfigViewportSize
    {
        get => _styleViewportSize.Value;
        set
        {
            if (_styleViewportSize.SetLocal(value))
                NotifyPropertyChanged(ViewportSizeChangedArgs);
        }
    }

    /// <summary>Gets or sets the minimum thumb extent stored in the style property.</summary>
    internal float ConfigMinimumThumbExtent
    {
        get => _styleMinimumThumbExtent.Value;
        set
        {
            if (_styleMinimumThumbExtent.SetLocal(value))
                NotifyPropertyChanged(MinimumThumbExtentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the minimum thumb length along the scrollbar axis in logical UI units; defaults to 24.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float MinimumThumbExtent
    {
        get => ConfigMinimumThumbExtent;
        set => ConfigMinimumThumbExtent = value;
    }

    /// <summary>Gets or sets the thickness stored in the style property.</summary>
    internal float ConfigScrollBarThickness
    {
        get => _styleScrollBarThickness.Value;
        set
        {
            if (_styleScrollBarThickness.SetLocal(value))
                NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the scrollbar thickness in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ScrollBarThickness
    {
        get => ConfigScrollBarThickness;
        set => ConfigScrollBarThickness = value;
    }
}

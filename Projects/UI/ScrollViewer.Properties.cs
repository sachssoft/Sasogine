using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class ScrollViewer
{
    /// <summary>Gets whether retained geometry still belongs to unchanged, successfully measured content.</summary>
    private bool CanReuseGeometry => _layoutCacheReady && ReferenceEquals(_cachedContent, _content) && (_content?.HasValidMeasure ?? true);

    /// <summary>Gets whether this viewer currently owns a pointer-driven scroll gesture.</summary>
    public bool IsSwiping => _isSwiping;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ScrollViewer";

    /// <summary>
    /// Gets the independent horizontal scrollbar controlling the content offset.
    /// </summary>
    public ScrollBar HorizontalScrollBar
    {
        get;
    }

    /// <summary>
    /// Gets the independent vertical scrollbar controlling the content offset.
    /// </summary>
    public ScrollBar VerticalScrollBar
    {
        get;
    }

    /// <summary>
    /// Gets the arranged content viewport in workspace logical coordinates.
    /// </summary>
    public Bounds2 ViewportBounds => _viewport;

    /// <summary>
    /// Gets the measured content extent before clipping or scrolling.
    /// </summary>
    public Size2 Extent => _extent;

    /// <summary>
    /// Gets or sets the horizontal scrollbar visibility policy; defaults to automatic.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => ConfigHorizontalScrollBarVisibility;
        set => ConfigHorizontalScrollBarVisibility = value;
    }

    /// <summary>
    /// Gets or sets the vertical scrollbar visibility policy; defaults to automatic.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => ConfigVerticalScrollBarVisibility;
        set => ConfigVerticalScrollBarVisibility = value;
    }

    /// <summary>
    /// Gets or sets the single owned content control, or null for an empty viewport.
    /// </summary>
    public Control? Content
    {
        get => ConfigContent;
        set => ConfigContent = value;
    }

    /// <summary>Gets whether at least one arranged scroll axis has a nonempty range.</summary>
    private bool HasScrollableAxis => _horizontal && HorizontalScrollBar.Maximum > HorizontalScrollBar.Minimum || _vertical && VerticalScrollBar.Maximum > VerticalScrollBar.Minimum;

    /// <summary>Gets or locally overrides the effective scrollbar thickness.</summary>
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

    /// <summary>Gets or locally overrides the horizontal scrollbar visibility policy.</summary>
    internal ScrollBarVisibility ConfigHorizontalScrollBarVisibility
    {
        get => _styleHorizontalScrollBarVisibility.Value;
        set
        {
            if (_styleHorizontalScrollBarVisibility.SetLocal(value))
                NotifyPropertyChanged(HorizontalScrollBarVisibilityChangedArgs);
        }
    }

    /// <summary>Gets or locally overrides the vertical scrollbar visibility policy.</summary>
    internal ScrollBarVisibility ConfigVerticalScrollBarVisibility
    {
        get => _styleVerticalScrollBarVisibility.Value;
        set
        {
            if (_styleVerticalScrollBarVisibility.SetLocal(value))
                NotifyPropertyChanged(VerticalScrollBarVisibilityChangedArgs);
        }
    }

    /// <summary>Gets or replaces logically owned content through the shared ownership mechanism.</summary>
    internal Control? ConfigContent
    {
        get => _storedContent;
        set => SetOwnedControl(ref _storedContent, value, ContentChangedArgs);
    }

    /// <summary>Gets or sets whether touch swiping and optional mouse dragging can scroll the viewport. Defaults to true.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsSwipeEnabled
    {
        get => _styleIsSwipeEnabled.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsSwipeEnabled.SetLocal(value))
                NotifyPropertyChanged(IsSwipeEnabledArgs);
        }
    }

    /// <summary>Gets or sets whether the primary mouse button can drag-scroll content when IsSwipeEnabled is true. Defaults to false.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsMouseDragEnabled
    {
        get => _styleIsMouseDragEnabled.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsMouseDragEnabled.SetLocal(value))
                NotifyPropertyChanged(IsMouseDragEnabledArgs);
        }
    }

    /// <summary>Gets or sets the positive movement threshold in logical UI units before scrolling captures the pointer. Defaults to 12.</summary>
    [StyleProperty(Category = "Interaction", Step = 1, Unit = "px")]
    public float SwipeThreshold
    {
        get => _styleSwipeThreshold.Value;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleSwipeThreshold.SetLocal(value))
                NotifyPropertyChanged(SwipeThresholdArgs);
        }
    }
}

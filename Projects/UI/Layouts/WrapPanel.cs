using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls.Layouts;

/// <summary>
/// Wraps children into successive rows or columns in stable insertion order.
/// </summary>
public partial class WrapPanel : ContainerControl
{
    /// <summary>Identifies changes to LineSpacing.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LineSpacingChangedArgs = new(nameof(LineSpacing));

    /// <summary>Identifies changes to Orientation.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs OrientationChangedArgs = new(nameof(Orientation));

    /// <summary>Identifies changes to Spacing.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SpacingChangedArgs = new(nameof(Spacing));

    /// <summary>Stores the styled or locally assigned orientation.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

    /// <summary>Stores the styled or locally assigned line spacing.</summary>
    private StyleProperty<float> _styleLineSpacing = new(8f);

    /// <summary>Stores the styled or locally assigned spacing.</summary>
    private StyleProperty<float> _styleSpacing = new(8f);

    /// <summary>
    /// Initializes a new wrap panel instance.
    /// </summary>
    public WrapPanel() : base()
    {
    }

    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>
    /// Gets or sets the horizontal or vertical direction in which children are added before wrapping; defaults to horizontal.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => ConfigOrientation;
        set => ConfigOrientation = value;
    }

    /// <summary>
    /// Gets or sets the nonnegative spacing between children in a row or column; defaults to 8 logical UI units.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Spacing
    {
        get => ConfigSpacing;
        set => ConfigSpacing = value;
    }

    /// <summary>
    /// Gets or sets the nonnegative spacing between wrapped rows or columns; defaults to 8 logical UI units.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float LineSpacing
    {
        get => ConfigLineSpacing;
        set => ConfigLineSpacing = value;
    }

    /// <summary>Gets or sets the spacing stored in the style property.</summary>
    internal float ConfigSpacing
    {
        get => _styleSpacing.Value;
        set
        {
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }

    /// <summary>Gets or sets the orientation stored in the style property.</summary>
    internal Orientation ConfigOrientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the line spacing stored in the style property.</summary>
    internal float ConfigLineSpacing
    {
        get => _styleLineSpacing.Value;
        set
        {
            if (_styleLineSpacing.SetLocal(value))
                NotifyPropertyChanged(LineSpacingChangedArgs);
        }
    }

    /// <summary>Measures the wrapped child geometry and optionally arranges children within the supplied bounds.</summary>
    /// <param name="size">The available size for wrapping the children.</param>
    /// <param name="bounds">The arrangement bounds, or null to measure only.</param>
    /// <returns>The total extent required by visible wrapped children.</returns>
    private Size2 LayoutChildren(Size2 size, Bounds2? bounds)
    {
        if (!float.IsFinite(Spacing) || Spacing < 0 || !float.IsFinite(LineSpacing) || LineSpacing < 0 || Orientation is not (Orientation.Horizontal or Orientation.Vertical))
            throw new InvalidOperationException("Invalid wrap configuration.");
        bool horizontal = Orientation == Orientation.Horizontal;
        float limit = horizontal ? size.Width : size.Height;
        float main = 0, cross = 0, lineCross = 0, max = 0;
        bool occupied = false;
        int lineStart = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            Control child = Children[i];
            if (!child.IsVisible)
            {
                if (bounds.HasValue)
                    child.Arrange(Bounds2.Zero);
                continue;
            }
            float childMain = horizontal ? child.DesiredSize.Width : child.DesiredSize.Height, childCross = horizontal ? child.DesiredSize.Height : child.DesiredSize.Width;
            if (occupied && main + Spacing + childMain > limit)
            {
                if (bounds is Bounds2 lineBounds)
                    ArrangeLine(lineBounds, lineStart, i, cross, lineCross, horizontal);
                lineStart = i;
                max = MathF.Max(max, main);
                cross += lineCross + LineSpacing;
                main = 0;
                lineCross = 0;
                occupied = false;
            }

            if (occupied)
                main += Spacing;
            main += childMain;
            lineCross = MathF.Max(lineCross, childCross);
            occupied = true;
        }

        if (occupied && bounds is Bounds2 lastBounds)
            ArrangeLine(lastBounds, lineStart, Children.Count, cross, lineCross, horizontal);
        max = MathF.Max(max, main);
        cross += lineCross;
        return horizontal ? new Size2(max, cross) : new Size2(cross, max);
    }

    /// <summary>Arranges a completed line using its shared cross-axis extent.</summary>
    /// <param name="bounds">The panel content bounds.</param>
    /// <param name="start">The first child index in the line.</param>
    /// <param name="end">The exclusive last child index in the line.</param>
    /// <param name="cross">The cross-axis offset of the line.</param>
    /// <param name="lineCross">The line height or column width.</param>
    /// <param name="horizontal">Whether children are arranged in rows.</param>
    private void ArrangeLine(Bounds2 bounds, int start, int end, float cross, float lineCross, bool horizontal)
    {
        float main = 0;
        for (int i = start; i < end; i++)
        {
            Control child = Children[i];
            if (!child.IsVisible)
                continue;
            float extent = horizontal ? child.DesiredSize.Width : child.DesiredSize.Height;
            child.Arrange(horizontal ? new Bounds2(bounds.X + main, bounds.Y + cross, extent, lineCross) :
                new Bounds2(bounds.X + cross, bounds.Y + main, lineCross, extent));
            main += extent + Spacing;
        }
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        foreach (Control child in Children)
            child.Measure(context, available);
        return LayoutChildren(available, null);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 contentBounds) => LayoutChildren(contentBounds.Size, contentBounds);

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The explicit style values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(Spacing):
                    if (_styleSpacing.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(SpacingChangedArgs);
                    break;
                case nameof(Orientation):
                    if (_styleOrientation.Apply(Converters.Convert<Orientation>("Orientation", entry.Value)))
                        NotifyPropertyChanged(OrientationChangedArgs);
                    break;
                case nameof(LineSpacing):
                    if (_styleLineSpacing.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(LineSpacingChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(Spacing):
                return _styleSpacing.HasLocalValue;
            case nameof(Orientation):
                return _styleOrientation.HasLocalValue;
            case nameof(LineSpacing):
                return _styleLineSpacing.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The style property whose local assignment is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(Spacing):
                if (_styleSpacing.ClearLocal())
                    NotifyPropertyChanged(SpacingChangedArgs);
                return;
            case nameof(Orientation):
                if (_styleOrientation.ClearLocal())
                    NotifyPropertyChanged(OrientationChangedArgs);
                return;
            case nameof(LineSpacing):
                if (_styleLineSpacing.ClearLocal())
                    NotifyPropertyChanged(LineSpacingChangedArgs);
                return;
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        if (_styleSpacing.BeginStyle(8f))
            NotifyPropertyChanged(SpacingChangedArgs);
        if (_styleOrientation.BeginStyle(Orientation.Horizontal))
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleLineSpacing.BeginStyle(8f))
            NotifyPropertyChanged(LineSpacingChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleSpacing.CommitStyle())
            NotifyPropertyChanged(SpacingChangedArgs);
        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleLineSpacing.CommitStyle())
            NotifyPropertyChanged(LineSpacingChangedArgs);
    }
}

using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Layouts;

public abstract partial class VirtualizingPanel
{
    /// <summary>Gets or sets the owning items control.</summary>
    internal ItemsControl? ItemsOwner { get; set; }

    /// <summary>Gets the column count used by keyboard navigation after arrangement.</summary>
    internal int ArrangedColumns => Math.Max(1, _lastColumns);

    /// <summary>Gets the arranged distance between the starts of neighboring rows.</summary>
    internal float ArrangedRowStride => _lastStride;

    /// <summary>Gets the logical gap between slots.</summary>
    public float Spacing { get; init; }

    /// <summary>Gets the number of extra rows realized on each side of the viewport.</summary>
    public int OverscanRows { get; init; } = 2;

    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;
}

using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Layouts;

/// <summary>Virtualizes uniform tiles and adapts their column count and size to the viewport.</summary>
public sealed partial class VirtualAdaptiveTilePanel : VirtualizingPanel
{

    /// <summary>Gets the preferred tile size used to determine columns and aspect ratio.</summary>
    public Size2 PreferredTileSize { get; init; } = new(128);

    /// <summary>Gets the minimum logical tile dimensions. Both components must be finite and positive. Defaults to 16 by 16.</summary>
    public Size2 MinTileSize { get; init; } = new(16);

    /// <inheritdoc/>
    protected override Size2 GetSlot(float width, out int columns)
    {
        Size2 preferred = PreferredTileSize;
        Size2 minimum = MinTileSize;
        if (!float.IsFinite(preferred.Width) || !float.IsFinite(preferred.Height) || preferred.Width <= 0 || preferred.Height <= 0 ||
            !float.IsFinite(minimum.Width) || !float.IsFinite(minimum.Height) || minimum.Width <= 0 || minimum.Height <= 0)
            throw new InvalidOperationException("The preferred and minimum tile sizes must be finite and positive.");

        return AdaptiveTilePanel.CalculateTileSize(new Size2(width > 0 ? width : preferred.Width, 0),
            Math.Max(1, ItemsOwner?.ItemCount ?? 0), preferred, minimum, true, Orientation.Horizontal, Spacing, out columns);
    }
}

using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Layouts;

/// <summary>Virtualizes a single column of fixed-height items.</summary>
public sealed partial class VirtualStackPanel : VirtualizingPanel
{
    /// <inheritdoc/>
    protected override Size2 GetSlot(float width, out int columns)
    {
        columns = 1;
        return new Size2(width, ItemHeight);
    }
}

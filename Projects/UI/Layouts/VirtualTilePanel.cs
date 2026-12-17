using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Layouts;

/// <summary>Virtualizes uniform fixed-size tiles across a configured number of columns.</summary>
public sealed partial class VirtualTilePanel : VirtualizingPanel
{
    /// <inheritdoc/>
    protected override Size2 GetSlot(float width, out int columns)
    {
        columns = Columns;
        return TileSize;
    }
}

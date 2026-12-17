using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Layouts;

public sealed partial class VirtualTilePanel
{
    /// <summary>Gets the number of columns in each row.</summary>
    public int Columns { get; init; } = 3;

    /// <summary>Gets the fixed logical tile size.</summary>
    public Size2 TileSize { get; init; } = new(128);
}

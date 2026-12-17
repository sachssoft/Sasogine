using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls.Layouts;

public sealed partial class VirtualAdaptiveTilePanel
{
    /// <summary>Gets the preferred tile size used to determine columns and aspect ratio.</summary>
    public Size2 PreferredTileSize { get; init; } = new(128);
}

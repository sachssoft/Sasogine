using Microsoft.Xna.Framework;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Describes a validated skin region without requiring its graphics resources.</summary>
/// <param name="Source">The source rectangle for a single region, or an empty rectangle for a composite.</param>
/// <param name="Mode">The legacy scaling mode or the explicit core region type name.</param>
/// <param name="Slice">The validated nine-patch border extents, when applicable.</param>
public sealed record SkinRegion(Rectangle Source, string Mode, PixelInsets2 Slice)
{
    /// <summary>Gets the optional rendered nine-patch border extents.</summary>
    public PixelInsets2? DestinationInsets { get; init; }

    /// <summary>Gets the natural logical size derived from source pixel dimensions.</summary>
    public Size2 NaturalSize
    {
        get;
        init;
    } = new(Source.Width, Source.Height);
}

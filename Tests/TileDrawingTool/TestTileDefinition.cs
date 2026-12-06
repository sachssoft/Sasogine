using Sachssoft.Engine.World.Tiles;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Provides a named tile definition for testing application-defined equivalence.</summary>
internal sealed class TestTileDefinition : ITileDefinition
{
    /// <summary>Initializes a tile definition with a matching identifier.</summary>
    /// <param name="id">The identifier used for fill matching.</param>
    public TestTileDefinition(string id)
    {
        Id = id;
    }

    /// <summary>Gets the logical tile identifier.</summary>
    public string Id
    {
        get;
    }
}

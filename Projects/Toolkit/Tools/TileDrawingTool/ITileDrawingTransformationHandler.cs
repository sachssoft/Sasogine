using Sachssoft.Engine.World.Tiles;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Extends the drawing handler with application-defined tile property transformations.</summary>
/// <remarks>
/// Implementations must not modify the source definition, map or editor history.
/// Transformed definitions must remain valid independently of the source definition.
/// </remarks>
public interface ITileDrawingTransformationHandler : ITileDrawingHandler
{
    /// <summary>Transforms application-defined properties of a tile definition.</summary>
    /// <param name="tile">The original tile definition.</param>
    /// <param name="transformation">The geometric transformation being applied.</param>
    /// <param name="sourceCell">The relative source coordinate within the original stamp.</param>
    /// <param name="destinationCell">The relative destination coordinate within the transformed stamp.</param>
    /// <param name="sourceSize">The original stamp dimensions.</param>
    /// <param name="destinationSize">The transformed stamp dimensions.</param>
    /// <param name="result">The transformed definition, or null when rejected.</param>
    /// <returns>Whether the tile definition was successfully transformed.</returns>
    bool TryTransformTile(ITileDefinition tile, TileDrawingTransformation transformation,
        Coordinate2 sourceCell, Coordinate2 destinationCell, Coordinate2 sourceSize,
        Coordinate2 destinationSize, [NotNullWhen(true)] out ITileDefinition? result);
}

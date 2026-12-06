using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Defines an extensible, graphics-independent geometry for drawing tiles.
/// </summary>
public abstract class TileDrawingShape
{
    /// <summary>
    /// Gets whether the tool accumulates the shape along successive cursor segments.
    /// </summary>
    public virtual bool IsContinuous => false;

    /// <summary>
    /// Enumerates the candidate grid cells covered by the current shape.
    /// </summary>
    /// <param name="context">The operation containing the start and end grid coordinates.</param>
    /// <returns>The candidate cells before applying brush density or placement rules.</returns>
    /// <remarks>
    /// Implementations must not modify the map and must produce deterministic results
    /// for the same context and shape settings.
    /// </remarks>
    public abstract IEnumerable<Coordinate2> GetCells(TileDrawingContext context);
}

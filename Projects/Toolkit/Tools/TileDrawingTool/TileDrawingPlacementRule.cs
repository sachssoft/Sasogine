using Sachssoft.Engine.World.Tiles;
using System;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Describes a destination-cell filter shared by drawing, fills, stamps and moves.</summary>
public readonly struct TileDrawingPlacementRule
{
    /// <summary>Initializes a placement rule.</summary>
    /// <param name="mode">The destination-cell filter.</param>
    /// <param name="matchingTile">The definition to compare in matching mode, or null to match empty cells.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined placement mode.</exception>
    public TileDrawingPlacementRule(TileDrawingPlacementMode mode, ITileDefinition? matchingTile = null)
    {
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));

        Mode = mode;
        MatchingTile = matchingTile;
    }

    /// <summary>Gets the destination-cell filter. The default rule permits overwriting.</summary>
    public TileDrawingPlacementMode Mode
    {
        get;
    }

    /// <summary>Gets the definition to match when using matching mode, or null for empty cells.</summary>
    public ITileDefinition? MatchingTile
    {
        get;
    }

    /// <summary>Determines whether an existing destination tile satisfies the configured rule.</summary>
    /// <param name="handler">The application-owned handler providing optional tile matching semantics.</param>
    /// <param name="existing">The existing destination definition, or null for an empty cell.</param>
    /// <returns>Whether the requested change is permitted by this rule.</returns>
    /// <remarks>The handler's individual placement validation is still required after this filter succeeds.</remarks>
    public bool Allows(ITileDrawingHandler handler, ITileDefinition? existing)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return Mode switch
        {
            TileDrawingPlacementMode.Overwrite => true,
            TileDrawingPlacementMode.EmptyOnly => existing == null,
            TileDrawingPlacementMode.OccupiedOnly => existing != null,
            TileDrawingPlacementMode.MatchingOnly => handler is ITileDrawingFillHandler fillHandler
                ? fillHandler.TilesMatch(existing, MatchingTile)
                : object.Equals(existing, MatchingTile),
            _ => false
        };
    }
}

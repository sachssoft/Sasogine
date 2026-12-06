using Sachssoft.Engine.Components.Services;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Extends a tile drawing handler with application-owned reversible operations for the existing history service.
/// </summary>
public interface ITileDrawingHistoryHandler : ITileDrawingHandler
{
    /// <summary>Prepares one reversible action for an entire confirmed tile drawing operation.</summary>
    /// <param name="context">The completed operation, including its layer and interaction mode.</param>
    /// <param name="changes">The pending cell changes shown by the cursor.</param>
    /// <param name="action">The reversible action, or null if the operation is rejected.</param>
    /// <returns>Whether a complete, validated history action was prepared.</returns>
    /// <remarks>
    /// Preparing the action must not change the world. The action must retain its own
    /// snapshots, not the supplied preview collection, and must restore all affected
    /// application state, including optional automatic tile changes. Execute and undo
    /// must apply the respective complete state atomically or throw without changing it.
    /// The history service executes the action, so implementations must not independently
    /// apply it or record a second history entry.
    /// </remarks>
    bool TryCreateHistoryAction(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes,
        [NotNullWhen(true)] out HistoryAction? action);
}

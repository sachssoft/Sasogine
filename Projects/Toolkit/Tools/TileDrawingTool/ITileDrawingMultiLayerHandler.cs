using Sachssoft.Engine.Components.Services;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Supports atomic area editing across all addressable tile layers.</summary>
/// <remarks>Every layered change carries its explicit layer index. Validate the final state of the complete batch, including dependencies between layers.</remarks>
public interface ITileDrawingMultiLayerHandler : ITileDrawingHistoryHandler
{
    /// <summary>Gets the number of contiguous layers, indexed from zero. At least two layers are required for multi-layer selection.</summary>
    int LayerCount { get; }

    /// <summary>Validates an entire layered preview without changing the map or history.</summary>
    /// <param name="context">The selection or placement context.</param>
    /// <param name="changes">The complete final layered cell changes.</param>
    /// <returns>Whether the complete operation is permitted.</returns>
    bool CanApplyLayerChanges(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes);

    /// <summary>Prepares one reversible action for the complete layered operation.</summary>
    /// <param name="context">The completed operation.</param>
    /// <param name="changes">The complete final layered cell changes.</param>
    /// <param name="action">The atomic history action, or null when rejected.</param>
    /// <returns>Whether the complete action was prepared.</returns>
    /// <remarks>Revalidate before preparation. Execution and undo must restore the respective complete state atomically. Do not retain the supplied collection.</remarks>
    bool TryCreateLayerHistoryAction(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes, [NotNullWhen(true)] out HistoryAction? action);
}

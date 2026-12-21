using Sachssoft.Engine.Components.Services;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Commits completed tile drawing operations directly or through the shared history service.</summary>
internal static class TileDrawingCommitter
{
    /// <summary>Submits a complete operation exactly once to its application-owned handler.</summary>
    /// <param name="handler">The tile drawing handler.</param>
    /// <param name="history">The optional history service.</param>
    /// <param name="context">The completed operation.</param>
    /// <param name="changes">The changes shown by the final preview.</param>
    /// <returns>Whether the operation was accepted.</returns>
    internal static bool TryCommit(ITileDrawingHandler handler, HistoryService? history,
        TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes)
    {
        if (changes.Count == 0)
            return true;

        if (changes[0].LayerIndex.HasValue)
        {
            if (handler is not ITileDrawingMultiLayerHandler multiLayer ||
                !multiLayer.TryCreateLayerHistoryAction(context, changes, out var layeredAction))
                return false;

            if (history == null)
                layeredAction.Execute();
            else
                history.Execute(layeredAction);

            return true;
        }

        if (history == null)
            return handler.TryApplyChanges(context, changes);

        if (handler is not ITileDrawingHistoryHandler historyHandler)
            throw new InvalidOperationException("The tile drawing handler does not support history actions.");

        if (!historyHandler.TryCreateHistoryAction(context, changes, out var action))
            return false;

        history.Execute(action);
        return true;
    }
}

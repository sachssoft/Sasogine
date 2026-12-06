using Sachssoft.Engine.Components.Services;
using Sachssoft.Engine.Input;
using Sachssoft.Engine.World.Tiles;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Manages rectangular selection, stamp placement, and transactional area moves.</summary>
internal sealed class TileDrawingAreaEditor
{
    /// <summary>The reusable map of final cell changes, including overlapping source and destination cells.</summary>
    private readonly Dictionary<Coordinate2, ITileDefinition?> _changes = new();

    /// <summary>Tracks final destination cells to distinguish placement rules from clearing the move source.</summary>
    private readonly HashSet<Coordinate2> _destinations = new();

    /// <summary>The application-owned tile map handler.</summary>
    private readonly ITileDrawingHandler _handler;

    /// <summary>The shared shader-independent cursor.</summary>
    private readonly TileDrawingCursor _cursor;

    /// <summary>The cursor cell at the start of the active operation.</summary>
    private Coordinate2 _start;

    /// <summary>The grid captured at the start of the active operation.</summary>
    private TileDrawingGrid? _activeGrid;

    /// <summary>The active area interaction mode.</summary>
    private TileDrawingMode? _activeMode;

    /// <summary>The destination rule captured for the active area operation.</summary>
    private TileDrawingPlacementRule _placementRule;

    /// <summary>The complete source selection captured for moving.</summary>
    private TileDrawingSelection? _source;

    /// <summary>The stamp captured at the start of the active operation.</summary>
    private TileDrawingStamp? _activeStamp;

    /// <summary>Whether to skip empty stamp cells during the active operation.</summary>
    private bool _skipEmpty;

    /// <summary>The layer captured at the start of the active operation.</summary>
    private int _layer;

    /// <summary>Initializes the area editing implementation.</summary>
    /// <param name="handler">The underlying tile map handler.</param>
    /// <param name="cursor">The cursor shared with the drawing tool.</param>
    public TileDrawingAreaEditor(ITileDrawingHandler handler, TileDrawingCursor cursor)
    {
        _handler = handler;
        _cursor = cursor;
    }

    /// <summary>Gets the completed selection, if one exists.</summary>
    public TileDrawingSelection? Selection
    {
        get;
        private set;
    }

    /// <summary>Gets or sets the stamp used by stamp mode.</summary>
    public TileDrawingStamp? Stamp
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether empty source cells leave destination cells unchanged.</summary>
    public bool SkipEmptyStampCells
    {
        get;
        set;
    } = true;

    /// <summary>Gets whether selection or placement is currently being dragged.</summary>
    public bool IsActive => _activeMode.HasValue;

    /// <summary>Gets the active operation's captured grid, if any.</summary>
    public TileDrawingGrid? ActiveGrid => _activeGrid;

    /// <summary>Gets the result of the most recent attempted placement.</summary>
    public bool? LastCommitSucceeded
    {
        get;
        private set;
    }

    /// <summary>Copies the completed selection into the current stamp without changing the world.</summary>
    /// <param name="maximumCells">The maximum permitted number of selected cells.</param>
    /// <returns>Whether the complete selection was captured.</returns>
    public bool CopySelection(int maximumCells)
    {
        if (IsActive || Selection is not { } selection ||
            !TileDrawingStamp.TryCapture(_handler, selection, maximumCells, out var stamp))
        {
            return false;
        }

        Stamp = stamp;
        return true;
    }

    /// <summary>Removes the completed rectangular selection and discards any active area operation.</summary>
    public void ClearSelection()
    {
        Cancel();
        Selection = null;
    }

    /// <summary>Discards the active area preview without changing the map or the completed selection.</summary>
    public void Cancel()
    {
        _activeMode = null;
        _activeGrid = null;
        _activeStamp = null;
        _source = null;
        _changes.Clear();
        _destinations.Clear();
        _cursor.Clear();
        _cursor.Selection = null;
    }

    /// <summary>Processes the area editing interaction flags and refreshes the pending preview.</summary>
    /// <param name="mode">The selected area mode.</param>
    /// <param name="grid">The grid for new operations.</param>
    /// <param name="layer">The layer for new operations.</param>
    /// <param name="action">The primary action flags.</param>
    /// <param name="cell">The current cursor cell, or null outside the viewport.</param>
    /// <param name="seed">The shared operation seed.</param>
    /// <param name="maximumCells">The maximum permitted number of source and output cells.</param>
    /// <param name="placementRule">The destination rule for new operations.</param>
    /// <param name="history">The optional shared editor history service.</param>
    public void ProcessInput(TileDrawingMode mode, TileDrawingGrid grid, int layer,
        InteractionFlags action, Coordinate2? cell, int seed, int maximumCells,
        TileDrawingPlacementRule placementRule, HistoryService? history)
    {
        bool pressed = (action & InteractionFlags.WasJustPressed) != 0;
        bool held = (action & InteractionFlags.IsPressed) != 0;
        bool released = (action & InteractionFlags.WasJustReleased) != 0;
        _cursor.Grid = _activeGrid ?? grid;
        _cursor.Cell = cell;

        if (cell is not { } current)
        {
            if (IsActive && (released || !held))
                Cancel();

            if (!IsActive)
            {
                _cursor.Clear();
                _cursor.Selection = Selection is { } selection && selection.LayerIndex == layer ? selection : null;
            }

            return;
        }

        if (!IsActive && pressed && layer >= 0)
            Begin(mode, grid, layer, current, maximumCells, placementRule);

        if (!IsActive)
        {
            ShowIdle(mode, layer, current, seed, maximumCells, placementRule);
            return;
        }

        if (!pressed && !held && !released)
        {
            Cancel();
            return;
        }

        _cursor.Clear();

        if (_activeMode == TileDrawingMode.Select)
        {
            var selection = new TileDrawingSelection(_layer, _start, current);
            _cursor.Selection = selection;

            if (!selection.TryGetSize(maximumCells, out _))
                _cursor.IsLimitExceeded = true;

            if (released)
            {
                if (!_cursor.IsLimitExceeded)
                    Selection = selection;

                Cancel();
                _cursor.Selection = Selection;
            }

            return;
        }

        var operation = new TileDrawingContext(_layer, _start, current, seed, mode, false);
        TileDrawingSelection? destination = BuildPlacement(operation, _activeStamp!, _source, _skipEmpty, maximumCells, _placementRule);

        if (!released)
            return;

        try
        {
            if (destination.HasValue && (!_source.HasValue || SourceMatches(_source.Value, _activeStamp!)))
            {
                LastCommitSucceeded = TileDrawingCommitter.TryCommit(_handler, history, operation, _cursor.Changes);

                if (LastCommitSucceeded == true && _activeMode == TileDrawingMode.Move)
                    Selection = destination;
            }
            else
            {
                LastCommitSucceeded = false;
            }
        }
        finally
        {
            Cancel();
            _cursor.Selection = Selection is { } selected && selected.LayerIndex == layer ? selected : null;
            _cursor.Cell = null;
        }
    }

    /// <summary>Captures the operation mode, source data, and initial cursor position.</summary>
    /// <param name="mode">The selected area interaction mode.</param>
    /// <param name="grid">The current grid.</param>
    /// <param name="layer">The current layer.</param>
    /// <param name="cell">The initial cursor cell.</param>
    /// <param name="maximumCells">The maximum permitted source size.</param>
    /// <param name="placementRule">The destination rule to capture.</param>
    private void Begin(TileDrawingMode mode, TileDrawingGrid grid, int layer, Coordinate2 cell,
        int maximumCells, TileDrawingPlacementRule placementRule)
    {
        LastCommitSucceeded = null;
        _source = null;
        _activeStamp = null;

        if (mode == TileDrawingMode.Stamp)
        {
            _activeStamp = Stamp;

            if (_activeStamp == null)
                return;
        }
        else if (mode == TileDrawingMode.Move)
        {
            if (Selection is not { } selection || selection.LayerIndex != layer || !selection.Contains(cell) ||
                !TileDrawingStamp.TryCapture(_handler, selection, maximumCells, out var stamp))
            {
                return;
            }

            _source = selection;
            _activeStamp = stamp;
        }
        else if (mode != TileDrawingMode.Select)
        {
            return;
        }

        _activeMode = mode;
        _activeGrid = grid;
        _layer = layer;
        _start = cell;
        _skipEmpty = SkipEmptyStampCells;
        _placementRule = placementRule;
    }

    /// <summary>Displays the completed selection or an uncommitted stamp at the hovered cell.</summary>
    /// <param name="mode">The selected area mode.</param>
    /// <param name="layer">The active layer.</param>
    /// <param name="cell">The hovered cell.</param>
    /// <param name="seed">The operation seed.</param>
    /// <param name="maximumCells">The maximum permitted number of preview cells.</param>
    /// <param name="placementRule">The current destination rule.</param>
    private void ShowIdle(TileDrawingMode mode, int layer, Coordinate2 cell, int seed,
        int maximumCells, TileDrawingPlacementRule placementRule)
    {
        _cursor.Clear();
        _cursor.Selection = Selection is { } selection && selection.LayerIndex == layer ? selection : null;

        if (mode == TileDrawingMode.Stamp && layer >= 0 && Stamp is { } stamp)
        {
            var operation = new TileDrawingContext(layer, cell, cell, seed, TileDrawingMode.Stamp, false);
            BuildPlacement(operation, stamp, null, SkipEmptyStampCells, maximumCells, placementRule);
        }
    }

    /// <summary>Builds the exact final changes for a stamp or move, resolving overlapping cells before validation.</summary>
    /// <param name="operation">The current operation context.</param>
    /// <param name="stamp">The captured source tile layout.</param>
    /// <param name="source">The original rectangular selection for a move, or null for stamp placement.</param>
    /// <param name="skipEmpty">Whether empty source cells leave destination cells untouched.</param>
    /// <param name="maximumCells">The maximum permitted number of changed cells.</param>
    /// <param name="placementRule">The rule applied only to destination changes, not source removal.</param>
    /// <returns>The valid destination rectangle, or null when the entire operation is rejected.</returns>
    private TileDrawingSelection? BuildPlacement(TileDrawingContext operation, TileDrawingStamp stamp,
        TileDrawingSelection? source, bool skipEmpty, int maximumCells, TileDrawingPlacementRule placementRule)
    {
        _changes.Clear();
        _destinations.Clear();
        _cursor.Selection = null;
        long left = operation.End.X;
        long top = operation.End.Y;

        if (source is { } original)
        {
            left -= (long)operation.Start.X - original.TopLeft.X;
            top -= (long)operation.Start.Y - original.TopLeft.Y;
        }

        long right = left + stamp.Size.X - 1L;
        long bottom = top + stamp.Size.Y - 1L;

        if ((long)stamp.Size.X * stamp.Size.Y > maximumCells)
        {
            _cursor.IsLimitExceeded = true;
            return null;
        }

        if (left < int.MinValue || top < int.MinValue || right > int.MaxValue || bottom > int.MaxValue)
        {
            _cursor.IsPlacementBlocked = true;
            return null;
        }

        var destination = new TileDrawingSelection(operation.LayerIndex,
            new Coordinate2((int)left, (int)top), new Coordinate2((int)right, (int)bottom));
        _cursor.Selection = destination;

        if (source is { } sourceSelection)
        {
            for (int y = 0; y < stamp.Size.Y; y++)
            {
                for (int x = 0; x < stamp.Size.X; x++)
                {
                    if (stamp.GetTile(x, y) != null)
                        _changes[new Coordinate2(sourceSelection.TopLeft.X + x, sourceSelection.TopLeft.Y + y)] = null;
                }
            }
        }

        for (int y = 0; y < stamp.Size.Y; y++)
        {
            for (int x = 0; x < stamp.Size.X; x++)
            {
                ITileDefinition? tile = stamp.GetTile(x, y);

                if (tile != null || !skipEmpty)
                {
                    var cell = new Coordinate2((int)left + x, (int)top + y);
                    _changes[cell] = tile;
                    _destinations.Add(cell);
                }

                if (_changes.Count > maximumCells)
                {
                    _cursor.IsLimitExceeded = true;
                    return null;
                }
            }
        }

        foreach (var pair in _changes)
        {
            if (!_handler.TryGetTile(operation.LayerIndex, pair.Key, out var existing))
            {
                _cursor.Clear();
                _cursor.IsPlacementBlocked = true;
                return null;
            }

            if (ReferenceEquals(existing, pair.Value))
                continue;

            // An overlapping source cell is treated as vacant for destination rules.
            ITileDefinition? destinationTile = source is { } originalSelection && originalSelection.Contains(pair.Key)
                ? null : existing;
            var change = new TileDrawingChange(pair.Key, pair.Value);

            if ((_destinations.Contains(pair.Key) && !placementRule.Allows(_handler, destinationTile)) ||
                !_handler.CanApplyChange(operation, change))
            {
                _cursor.Clear();
                _cursor.IsPlacementBlocked = true;
                return null;
            }

            _cursor.Add(change);
        }

        return destination;
    }

    /// <summary>Checks that the original tile definitions still match the captured move source.</summary>
    /// <param name="source">The original selected rectangle.</param>
    /// <param name="stamp">The captured source tile layout.</param>
    /// <returns>Whether every source definition still refers to the same tile selection.</returns>
    private bool SourceMatches(TileDrawingSelection source, TileDrawingStamp stamp)
    {
        for (int y = 0; y < stamp.Size.Y; y++)
        {
            for (int x = 0; x < stamp.Size.X; x++)
            {
                var cell = new Coordinate2(source.TopLeft.X + x, source.TopLeft.Y + y);

                if (!_handler.TryGetTile(source.LayerIndex, cell, out var tile) ||
                    !ReferenceEquals(tile, stamp.GetTile(x, y)))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

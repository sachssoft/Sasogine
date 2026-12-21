using Sachssoft.Engine.Components.Services;
using Sachssoft.Engine.Components.Tools.TileDrawing.Fills;
using Sachssoft.Engine.Components.Tools.TileDrawing.Shapes;
using Sachssoft.Engine.Graphics.Cameras;
using Sachssoft.Engine.Input;
using Sachssoft.Engine.Scenes;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides interactive tile drawing through the standard tool component and input infrastructure.
/// </summary>
/// <remarks>
/// Drawing operations build a preview without altering the map. A completed operation is
/// submitted once to the handler; cancellation discards it. Applications own rendering
/// resources, tile creation, undo history, and automatic tile updates.
/// </remarks>
public sealed class TileDrawingTool : ToolBase
{
    /// <summary>Tracks shape or fill anchors already expanded during the current preview.</summary>
    private readonly HashSet<Coordinate2> _anchors = new();

    /// <summary>Tracks final placement coordinates already considered during the current preview.</summary>
    private readonly HashSet<Coordinate2> _visited = new();

    /// <summary>The rectangular selection and stamp interaction implementation.</summary>
    private readonly TileDrawingAreaEditor _area;

    /// <summary>The last cursor cell processed during a continuous stroke.</summary>
    private Coordinate2 _last;

    /// <summary>The original cursor cell of the active stroke.</summary>
    private Coordinate2 _start;

    /// <summary>The optional shared editor history service.</summary>
    private HistoryService? _history;

    /// <summary>The camera that initiated the current stroke.</summary>
    private ICamera? _activeCamera;

    /// <summary>The camera associated with the latest input context.</summary>
    private ICamera? _camera;

    /// <summary>The brush selection and settings captured when a stroke begins.</summary>
    private TileDrawingBrush? _strokeBrush;

    /// <summary>The selected fill strategy, when fill mode is active.</summary>
    private TileDrawingFill? _fill;

    /// <summary>The fill strategy captured when a stroke begins.</summary>
    private TileDrawingFill? _strokeFill;

    /// <summary>The selected grid for new operations.</summary>
    private TileDrawingGrid _grid;

    /// <summary>The grid selected for the active stroke.</summary>
    private TileDrawingGrid? _strokeGrid;

    /// <summary>The configured drawing interaction mode.</summary>
    private TileDrawingMode _mode;

    /// <summary>The destination filter captured at the start of the active brush operation.</summary>
    private TileDrawingPlacementRule _strokePlacementRule;

    /// <summary>The shape selected for a new operation.</summary>
    private TileDrawingShape _shape = new Pencil();

    /// <summary>The shape captured when a stroke begins.</summary>
    private TileDrawingShape? _strokeShape;

    /// <summary>The latest input context supplied by the tool component.</summary>
    private ToolContext? _context;

    /// <summary>Whether the active stroke removes tiles.</summary>
    private bool _strokeErasing;

    /// <summary>Whether the current fill region has already been calculated.</summary>
    private bool _strokeFillPrepared;

    /// <summary>The result of the most recent attempted brush operation.</summary>
    private bool? _lastCommitSucceeded;

    /// <summary>The maximum number of candidates accepted for a preview.</summary>
    private int _maximumCells = 65536;

    /// <summary>The operation seed shared by hover, drag and commit.</summary>
    private int _seed = Random.Shared.Next();

    /// <summary>The active layer when a stroke begins.</summary>
    private int _strokeLayer;

    /// <summary>
    /// Occurs when the tool has a visible cursor preview to render using scene-owned resources.
    /// </summary>
    public event Action<SceneDrawContext, TileDrawingCursor>? DrawingCursor;

    /// <summary>Initializes a tile drawing tool.</summary>
    /// <param name="handler">The application-owned tile map handler.</param>
    /// <param name="grid">The grid used for world-to-cell mapping.</param>
    public TileDrawingTool(ITileDrawingHandler handler, TileDrawingGrid grid)
    {
        Handler = handler ?? throw new ArgumentNullException(nameof(handler));
        _grid = grid ?? throw new ArgumentNullException(nameof(grid));
        _area = new TileDrawingAreaEditor(Handler, Cursor);
    }

    /// <summary>Gets the application-owned tile drawing handler.</summary>
    public ITileDrawingHandler Handler
    {
        get;
    }

    /// <summary>Gets the brush settings used for new strokes.</summary>
    public TileDrawingBrush Brush
    {
        get;
    } = new();

    /// <summary>Gets the cursor and read-only drawing preview.</summary>
    public TileDrawingCursor Cursor
    {
        get;
    } = new();

    /// <summary>Gets or sets the destination rule used by new drawing and area placement operations.</summary>
    public TileDrawingPlacementRule PlacementRule
    {
        get;
        set;
    }

    /// <summary>Gets or sets the optional shared undo and redo history service.</summary>
    /// <exception cref="InvalidOperationException">Thrown if the handler cannot prepare history actions.</exception>
    public HistoryService? History
    {
        get => _history;
        set
        {
            if (value != null && Handler is not ITileDrawingHistoryHandler)
                throw new InvalidOperationException("The tile drawing handler does not support history actions.");

            if (!ReferenceEquals(_history, value))
            {
                CancelDrawing();
                _history = value;
            }
        }
    }

    /// <summary>Gets or sets the selected interaction mode, canceling active operations when changed.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined drawing mode.</exception>
    public TileDrawingMode Mode
    {
        get => _mode;
        set
        {
            if (!Enum.IsDefined(value))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_mode != value)
            {
                CancelDrawing();
                _mode = value;
            }
        }
    }

    /// <summary>Gets the completed area selection, if one exists.</summary>
    public TileDrawingSelection? Selection => _area.Selection;

    /// <summary>Gets or sets whether newly selected rectangles cover all tile layers.</summary>
    /// <exception cref="InvalidOperationException">Thrown if enabling the mode on a handler without multiple layers.</exception>
    public bool SelectAllLayers
    {
        get => _area.SelectAllLayers;
        set
        {
            if (value && (Handler is not ITileDrawingMultiLayerHandler handler || handler.LayerCount < 2))
                throw new InvalidOperationException("The tile drawing handler does not support multiple layers.");

            if (_area.SelectAllLayers != value)
            {
                ClearSelection();
                _area.SelectAllLayers = value;
            }
        }
    }

    /// <summary>Gets or sets the clipboard or application-provided tile stamp.</summary>
    public TileDrawingStamp? Stamp
    {
        get => _area.Stamp;
        set => _area.Stamp = value;
    }

    /// <summary>Gets or sets whether empty stamp cells leave destination cells unchanged.</summary>
    public bool SkipEmptyStampCells
    {
        get => _area.SkipEmptyStampCells;
        set => _area.SkipEmptyStampCells = value;
    }

    /// <summary>Gets or sets the grid used by new drawing operations.</summary>
    public TileDrawingGrid Grid
    {
        get => _grid;
        set => _grid = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or sets the selected shape used by new drawing operations.</summary>
    public TileDrawingShape Shape
    {
        get => _shape;
        set => _shape = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or sets the fill strategy. When null, the selected geometric shape is used.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the handler does not support fill operations.</exception>
    public TileDrawingFill? Fill
    {
        get => _fill;
        set
        {
            if (value != null && Handler is not ITileDrawingFillHandler)
                throw new InvalidOperationException("The tile drawing handler does not support fill operations.");

            _fill = value;
        }
    }

    /// <summary>
    /// Gets or sets whether to calculate entire fill regions while hovering before a stroke.
    /// When disabled, full fill previews are calculated only after the action starts.
    /// </summary>
    public bool PreviewFillOnHover
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the input camera. When null, the first scene camera is used.
    /// </summary>
    public ICamera? Camera
    {
        get;
        set;
    }

    /// <summary>Gets or sets the application-defined active layer index.</summary>
    public int LayerIndex
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether to erase cells instead of placing the selected tile.</summary>
    public bool IsErasing
    {
        get;
        set;
    }

    /// <summary>Gets whether a drawing stroke is currently active.</summary>
    public bool IsDrawing => _strokeShape != null || _area.IsActive;

    /// <summary>
    /// Gets whether the most recent nonempty operation was accepted by the handler,
    /// or null when no operation has completed since the last stroke began.
    /// </summary>
    public bool? LastCommitSucceeded => Mode == TileDrawingMode.Draw ? _lastCommitSucceeded : _area.LastCommitSucceeded;

    /// <summary>
    /// Gets or sets the maximum number of candidate cells in a drawing operation.
    /// An oversized operation is rejected rather than committed partially.
    /// </summary>
    public int MaximumCells
    {
        get => _maximumCells;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            _maximumCells = value;
        }
    }

    /// <inheritdoc/>
    public override void Update(SceneUpdateContext context)
    {
        if (_context is not { } toolContext)
            return;

        ICamera? drawingCamera = _activeCamera ?? Camera ??
            (context.Cameras.Length > 0 ? context.Cameras[0] : null);

        if (!ReferenceEquals(drawingCamera, toolContext.Camera))
            return;

        _camera = toolContext.Camera;
        TileDrawingGrid grid = _strokeGrid ?? _area.ActiveGrid ?? Grid;
        Coordinate2? cell = null;

        if (toolContext.CursorState.IsInViewport &&
            grid.TryGetCell(new Point2(toolContext.CursorState.GetWorldPosition(toolContext.Camera)), out var coordinate))
        {
            cell = coordinate;
        }

        ProcessInput(toolContext.Interactions, cell);
    }

    /// <inheritdoc/>
    public override void Draw(SceneDrawContext context)
    {
        if (IsEnabled && (Cursor.Cell.HasValue || Cursor.Selection.HasValue) && context.HasCamera &&
            ReferenceEquals(context.ViewCamera, _camera))
        {
            DrawingCursor?.Invoke(context, Cursor);
        }
    }

    /// <inheritdoc/>
    public override void Unload()
    {
        CancelDrawing();
        _context = null;
        _camera = null;
    }

    /// <summary>Discards the active drawing operation and hides its preview.</summary>
    public void CancelDrawing()
    {
        ResetStroke();
        _area.Cancel();
        Cursor.Cell = null;
    }

    /// <summary>Copies the completed area selection to the stamp clipboard without changing the map.</summary>
    /// <returns>Whether the entire selection could be copied.</returns>
    public bool CopySelection()
    {
        return !IsDrawing && _area.CopySelection(MaximumCells);
    }

    /// <summary>
    /// Removes the completed selection and captures its tiles in the stamp clipboard.
    /// </summary>
    /// <returns>Whether the selection was successfully cut.</returns>
    public bool CutSelection()
    {
        return !IsDrawing && _area.RemoveSelection(MaximumCells, _seed, History, true);
    }

    /// <summary>
    /// Removes the completed selection without modifying the stamp clipboard.
    /// </summary>
    /// <returns>Whether the selection was successfully deleted.</returns>
    public bool DeleteSelection()
    {
        return !IsDrawing && _area.RemoveSelection(MaximumCells, _seed, History, false);
    }

    /// <summary>Transforms the current clipboard stamp without modifying the tile map.</summary>
    /// <param name="transformation">The geometric transformation to apply.</param>
    /// <returns>Whether the complete clipboard transformation succeeded.</returns>
    public bool TransformStamp(TileDrawingTransformation transformation)
    {
        if (IsDrawing || Stamp is not { } stamp ||
            (long)stamp.Size.X * stamp.Size.Y * stamp.LayerCount > MaximumCells ||
            !stamp.TryTransform(transformation, Handler as ITileDrawingTransformationHandler,
                out var transformed))
        {
            return false;
        }

        Stamp = transformed;
        return true;
    }

    /// <summary>Transforms the completed selection across its selected layers as one transaction.</summary>
    /// <param name="transformation">The geometric transformation to apply.</param>
    /// <returns>Whether the complete transformation succeeded.</returns>
    public bool TransformSelection(TileDrawingTransformation transformation)
        => !IsDrawing && _area.TransformSelection(transformation, MaximumCells, _seed, PlacementRule, History);

    /// <summary>Selects an inclusive rectangular area in the configured layer scope.</summary>
    /// <param name="start">The first corner cell.</param>
    /// <param name="end">The opposite corner cell.</param>
    /// <returns>Whether the validated selection was applied.</returns>
    public bool SelectArea(Coordinate2 start, Coordinate2 end)
        => !IsDrawing && (SelectAllLayers || LayerIndex >= 0) &&
            _area.SelectArea(new TileDrawingSelection(SelectAllLayers ? 0 : LayerIndex, start, end, SelectAllLayers), MaximumCells);

    /// <summary>Clears the completed rectangular area selection and cancels any pending operation.</summary>
    public void ClearSelection()
    {
        CancelDrawing();
        _area.ClearSelection();
    }

    /// <inheritdoc/>
    protected override void ApplyContext(ToolContext context)
    {
        _context = context;
    }

    /// <summary>Processes logical input and grid positions independently of graphics resources.</summary>
    /// <param name="interactions">The current tool interaction flags.</param>
    /// <param name="cell">The current grid cell, or null outside the viewport.</param>
    internal void ProcessInput(ToolInteractions interactions, Coordinate2? cell)
    {
        ArgumentNullException.ThrowIfNull(interactions);

        if ((interactions.Cancel & (InteractionFlags.WasJustPressed | InteractionFlags.WasJustReleased)) != 0)
        {
            CancelDrawing();
            return;
        }

        if (Mode != TileDrawingMode.Draw)
        {
            _area.ProcessInput(Mode, Grid, LayerIndex, interactions.Action, cell, _seed, MaximumCells,
                PlacementRule, History);
            _activeCamera = _area.IsActive ? _camera : null;
            return;
        }

        Cursor.Cell = cell;
        Cursor.Grid = _strokeGrid ?? Grid;
        InteractionFlags action = interactions.Action;
        bool pressed = (action & InteractionFlags.WasJustPressed) != 0;
        bool held = (action & InteractionFlags.IsPressed) != 0;
        bool released = (action & InteractionFlags.WasJustReleased) != 0;

        if (cell is not { } current)
        {
            if (IsDrawing && (released || !held))
                CancelDrawing();

            return;
        }

        if (!IsDrawing && (interactions.Context & InteractionFlags.WasJustPressed) != 0 &&
            LayerIndex >= 0 && Handler.TryGetTile(LayerIndex, current, out var selected))
        {
            Brush.Tile = selected;
            Brush.Pattern = null;
            Brush.RandomTiles = null;
            IsErasing = false;
        }

        if (!IsDrawing && pressed && LayerIndex >= 0 && (IsErasing || Brush.HasTileSelection))
            BeginStroke(current);

        if (IsDrawing)
        {
            if (!held && !pressed && !released)
            {
                CancelDrawing();
                return;
            }

            UpdateStroke(current);

            if (released)
                CompleteStroke(current);

            return;
        }

        UpdateHover(current);
    }

    /// <summary>Captures the settings and seed for a new drawing stroke.</summary>
    /// <param name="cell">The initial grid cell.</param>
    private void BeginStroke(Coordinate2 cell)
    {
        _lastCommitSucceeded = null;
        _start = cell;
        _last = cell;
        _activeCamera = _camera;
        _strokeGrid = Grid;
        _strokeShape = Shape;
        _strokeFill = Fill;
        _strokeFillPrepared = false;
        _strokeLayer = LayerIndex;
        _strokeErasing = IsErasing;
        _strokeBrush = Brush.Capture();
        _strokePlacementRule = PlacementRule;
        Cursor.Clear();
        _anchors.Clear();
        _visited.Clear();
    }

    /// <summary>Updates the preview for a continuous stroke or a geometric shape.</summary>
    /// <param name="cell">The current grid cell.</param>
    private void UpdateStroke(Coordinate2 cell)
    {
        if (_strokeFill is { } fill)
        {
            if (!_strokeFillPrepared)
            {
                var fillContext = new TileDrawingContext(_strokeLayer, _start, _start, _seed, TileDrawingMode.Draw, _strokeErasing);
                AddFillCandidates(fill, fillContext, _strokeBrush!, _strokeErasing);
                _strokeFillPrepared = true;
            }

            return;
        }

        TileDrawingShape shape = _strokeShape!;
        bool continuous = shape.IsContinuous;

        if (!continuous)
        {
            Cursor.Clear();
            _anchors.Clear();
            _visited.Clear();
        }

        if (Cursor.IsLimitExceeded)
            return;

        var operation = new TileDrawingContext(_strokeLayer, _start, cell, _seed, TileDrawingMode.Draw, _strokeErasing);
        var segment = continuous ? new TileDrawingContext(_strokeLayer, _last, cell, _seed, TileDrawingMode.Draw, _strokeErasing) : operation;
        AddCandidates(shape.GetCells(segment), operation, _strokeBrush!, _strokeErasing);
        _last = cell;
    }

    /// <summary>Updates the preview of an operation that has not yet started.</summary>
    /// <param name="cell">The hovered grid cell.</param>
    private void UpdateHover(Coordinate2 cell)
    {
        Cursor.Clear();
        _anchors.Clear();
        _visited.Clear();

        if (LayerIndex < 0 || (!IsErasing && !Brush.HasTileSelection))
            return;

        var operation = new TileDrawingContext(LayerIndex, cell, cell, _seed, TileDrawingMode.Draw, IsErasing);
        if (Fill is { } fill)
        {
            if (PreviewFillOnHover)
                AddFillCandidates(fill, operation, Brush, IsErasing);

            return;
        }

        AddCandidates(Shape.GetCells(operation), operation, Brush, IsErasing);
    }

    /// <summary>Collects a complete fill region before applying density and placement rules.</summary>
    /// <param name="fill">The selected fill strategy.</param>
    /// <param name="operation">The context anchored at the initial cursor cell.</param>
    /// <param name="brush">The current brush settings.</param>
    /// <param name="erase">Whether to remove tiles.</param>
    private void AddFillCandidates(TileDrawingFill fill, TileDrawingContext operation, TileDrawingBrush brush, bool erase)
    {
        var handler = (ITileDrawingFillHandler)Handler;

        if (!fill.TryGetCells(operation, handler, MaximumCells, out var cells))
        {
            RejectOversizedPreview();
            return;
        }

        AddCandidates(cells, operation, brush, erase, true);
    }

    /// <summary>Collects valid candidate changes using stable density and the handler's placement rules.</summary>
    /// <param name="candidates">The grid cells produced by the shape or fill strategy.</param>
    /// <param name="operation">The complete drawing operation context.</param>
    /// <param name="brush">The captured brush settings.</param>
    /// <param name="erase">Whether to remove tiles.</param>
    /// <param name="isFill">Whether to constrain the brush footprint to the original fill region.</param>
    private void AddCandidates(IEnumerable<Coordinate2> candidates,
        TileDrawingContext operation, TileDrawingBrush brush, bool erase, bool isFill = false)
    {
        int enumerated = 0;
        int expanded = 0;
        TileDrawingPlacementRule placementRule = IsDrawing ? _strokePlacementRule : PlacementRule;

        foreach (var candidate in candidates)
        {
            if (enumerated == MaximumCells)
            {
                RejectOversizedPreview();
                return;
            }

            enumerated++;

            if (!_anchors.Add(candidate))
                continue;

            if (_anchors.Count > MaximumCells)
            {
                RejectOversizedPreview();
                return;
            }

            foreach (var proposed in brush.GetChanges(candidate, operation, erase, isFill))
            {
                if (expanded == MaximumCells)
                {
                    RejectOversizedPreview();
                    return;
                }

                expanded++;

                if (proposed is not { } change || !_visited.Add(change.Cell))
                    continue;

                if (_visited.Count > MaximumCells)
                {
                    RejectOversizedPreview();
                    return;
                }

                if (!Handler.TryGetTile(operation.LayerIndex, change.Cell, out var existing) ||
                    (erase && existing == null) || !placementRule.Allows(Handler, existing))
                {
                    continue;
                }

                if (Handler.CanApplyChange(operation, change))
                    Cursor.Add(change);
            }
        }
    }

    /// <summary>Rejects the entire preview when the operation exceeds the configured cell limit.</summary>
    private void RejectOversizedPreview()
    {
        Cursor.Clear();
        Cursor.IsLimitExceeded = true;
        _anchors.Clear();
        _visited.Clear();
    }

    /// <summary>Commits the pending preview as one handler transaction.</summary>
    /// <param name="cell">The final grid cell.</param>
    private void CompleteStroke(Coordinate2 cell)
    {
        try
        {
            if (!Cursor.IsLimitExceeded && Cursor.Changes.Count > 0)
            {
                Coordinate2 end = _strokeFill != null ? _start : cell;
                var operation = new TileDrawingContext(_strokeLayer, _start, end, _seed, TileDrawingMode.Draw, _strokeErasing);
                _lastCommitSucceeded = TileDrawingCommitter.TryCommit(Handler, History, operation, Cursor.Changes);
            }
        }
        finally
        {
            ResetStroke();
            Cursor.Grid = Grid;
            Cursor.Cell = null;
        }
    }

    /// <summary>Clears the stroke state and selects a seed for the next operation.</summary>
    private void ResetStroke()
    {
        _strokeShape = null;
        _strokeFill = null;
        _strokeFillPrepared = false;
        _strokeGrid = null;
        _strokeBrush = null;
        _activeCamera = null;
        _anchors.Clear();
        _visited.Clear();
        Cursor.Clear();
        _seed = Random.Shared.Next();
    }
}

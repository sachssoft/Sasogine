using Sachssoft.Engine;
using Sachssoft.Engine.Components.Services;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.Components.Tools.TileDrawing.Fills;
using Sachssoft.Engine.Input;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Exercises complete tile drawing operations without creating a graphics device.</summary>
internal static class InteractionChecks
{
    /// <summary>Runs input, transaction, history and area editing checks.</summary>
    public static void Run()
    {
        CheckDrawAndHistory();
        CheckFill();
        CheckAreas();
        CheckSelectionRemoval();
        CheckProgrammaticSelection();
        CheckStampTransformations();
        CheckSelectionTransformations();
        CheckPropertyTransformations();
        CheckMultiLayerAreas();
        Console.WriteLine("Interaction and history checks passed.");
    }

    /// <summary>Checks layered selection, copy, move, cut, paste, rejection and shared history.</summary>
    private static void CheckMultiLayerAreas()
    {
        var handler = new TestTileHandler(6, 6);
        var history = new HistoryService();
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            History = history,
            Mode = TileDrawingMode.Select,
            SelectAllLayers = true,
            LayerIndex = -1
        };
        var first = new TestTileDefinition("terrain");
        var second = new TestTileDefinition("entity");
        var source = new Coordinate2(1, 1);
        var destination = new Coordinate2(3, 3);
        handler.SetTile(source, first);
        handler.SetTile(source, second, 1);

        tool.MaximumCells = 1;
        Check.Require(!tool.SelectArea(source, source), "The limit must count every selected layer.");
        tool.MaximumCells = 64;
        Input(tool, source, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, source, InteractionFlags.WasJustReleased);
        Check.Require(tool.Selection is { AllLayers: true } && tool.CopySelection(),
            "Multi-layer selection must work without an active brush layer.");
        var stamp = tool.Stamp ?? throw new InvalidOperationException("Layered clipboard missing.");
        Check.Require(stamp.LayerCount == 2 && ReferenceEquals(stamp.GetTile(0, 0, 0), first) &&
            ReferenceEquals(stamp.GetTile(1, 0, 0), second) && history.UndoCount == 0,
            "Layer indices and clipboard capture must be preserved.");
        var pattern = new TileDrawingStamp(new Coordinate2(2, 1), [first, null, null, second], 2);
        var rotated = pattern.RotateClockwise();
        Check.Require(rotated.LayerCount == 2 && rotated.Size == new Coordinate2(1, 2) &&
            ReferenceEquals(rotated.GetTile(0, 0, 0), first) && ReferenceEquals(rotated.GetTile(1, 0, 1), second),
            "Stamp transformations must preserve every layer.");

        tool.Mode = TileDrawingMode.Stamp;
        Input(tool, destination, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Check.Require(tool.Cursor.Changes.Count == 2 && tool.Cursor.Changes.All(change => change.LayerIndex.HasValue) &&
            handler.GetTile(destination) == null && handler.GetTile(destination, 1) == null,
            "Layered placement preview must be exact and non-mutating.");
        Input(tool, destination, InteractionFlags.WasJustReleased);
        Check.Require(tool.LastCommitSucceeded == true && history.UndoCount == 1 &&
            ReferenceEquals(handler.GetTile(destination), first) && ReferenceEquals(handler.GetTile(destination, 1), second),
            "Copy placement must commit all layers as one action.");
        history.Undo();
        Check.Require(handler.GetTile(destination) == null && handler.GetTile(destination, 1) == null,
            "One undo must restore every layer.");
        history.Redo();
        Check.Require(ReferenceEquals(handler.GetTile(destination, 1), second), "Redo must restore the layered stamp.");

        var blocked = new Coordinate2(4, 4);
        handler.BlockedCell = blocked;
        handler.BlockedLayer = 1;
        Input(tool, blocked, InteractionFlags.WasJustPressed | InteractionFlags.WasJustReleased);
        Check.Require(tool.LastCommitSucceeded == false && history.UndoCount == 1 &&
            handler.GetTile(blocked) == null && handler.GetTile(blocked, 1) == null,
            "A rejected layered destination must not commit partially.");
        handler.BlockedCell = null;
        handler.BlockedLayer = null;

        tool.Mode = TileDrawingMode.Select;
        Check.Require(tool.SelectArea(source, source), "Layered move source missing.");
        tool.Mode = TileDrawingMode.Move;
        var moved = new Coordinate2(2, 1);
        Input(tool, source, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, moved, InteractionFlags.IsPressed);
        Input(tool, moved, InteractionFlags.WasJustReleased);
        Check.Require(tool.LastCommitSucceeded == true && history.UndoCount == 2 &&
            handler.GetTile(source) == null && handler.GetTile(source, 1) == null &&
            ReferenceEquals(handler.GetTile(moved), first) && ReferenceEquals(handler.GetTile(moved, 1), second),
            "Moving must relocate all layers atomically.");
        history.Undo();
        Check.Require(ReferenceEquals(handler.GetTile(source, 1), second) && handler.GetTile(moved, 1) == null,
            "Undo must restore the complete move source.");
        history.Redo();

        Check.Require(tool.CutSelection() && history.UndoCount == 3 && handler.GetTile(moved) == null &&
            handler.GetTile(moved, 1) == null && tool.Stamp is { LayerCount: 2 },
            "Cut must clear the selected layers and preserve the layered clipboard.");
        history.Undo();
        tool.Mode = TileDrawingMode.Select;
        Check.Require(tool.SelectArea(moved, moved), "Layered delete source missing.");
        var clipboard = tool.Stamp;
        Check.Require(tool.DeleteSelection() && ReferenceEquals(tool.Stamp, clipboard) &&
            handler.GetTile(moved) == null && handler.GetTile(moved, 1) == null,
            "Delete must preserve the clipboard and clear all selected layers.");
        history.Undo();
        tool.SelectAllLayers = false;
        tool.LayerIndex = 0;
        Check.Require(tool.SelectArea(moved, moved) && tool.CopySelection() && tool.Stamp is { LayerCount: 1 },
            "Existing single-layer selection must remain available.");
    }

    /// <summary>Checks fast input, placement filters, transactional previews, cancellation and history.</summary>
    private static void CheckDrawAndHistory()
    {
        var handler = new TestTileHandler(6, 4);
        var paint = new TestTileDefinition("paint");
        var occupied = new TestTileDefinition("occupied");
        handler.SetTile(new Coordinate2(1, 1), occupied);
        handler.BlockedCell = new Coordinate2(2, 1);
        var history = new HistoryService();
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            History = history,
            PlacementRule = new TileDrawingPlacementRule(TileDrawingPlacementMode.EmptyOnly)
        };
        tool.Brush.Tile = paint;
        var start = new Coordinate2(0, 1);
        var end = new Coordinate2(4, 1);
        Input(tool, start, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, end, InteractionFlags.IsPressed);
        var preview = tool.Cursor.Changes.ToArray();
        Check.Require(preview.Length == 3 && preview.All(change => handler.GetTile(change.Cell) == null),
            "Preview must contain the filtered stroke without modifying the map.");
        Input(tool, end, InteractionFlags.WasJustReleased);
        Check.Require(tool.LastCommitSucceeded == true && preview.All(change => ReferenceEquals(handler.GetTile(change.Cell), paint)),
            "The confirmed stroke must match the generated preview.");
        Check.Require(ReferenceEquals(handler.GetTile(new Coordinate2(1, 1)), occupied) &&
            handler.GetTile(new Coordinate2(2, 1)) == null, "Placement rules or handler rejection were bypassed.");
        Check.Require(history.UndoCount == 1 && handler.HistoryActionCount == 1 && handler.DirectCommitCount == 0,
            "A stroke must produce exactly one shared history action.");
        history.Undo();
        Check.Require(preview.All(change => handler.GetTile(change.Cell) == null), "Undo must restore the exact previous cells.");
        history.Redo();
        Check.Require(preview.All(change => ReferenceEquals(handler.GetTile(change.Cell), paint)), "Redo must restore the placement.");

        tool.PlacementRule = new TileDrawingPlacementRule(TileDrawingPlacementMode.Overwrite);
        tool.IsErasing = true;
        Input(tool, start, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        tool.ProcessInput(new ToolInteractions { Cancel = InteractionFlags.WasJustPressed }, start);
        Check.Require(!tool.IsDrawing && ReferenceEquals(handler.GetTile(start), paint) && history.UndoCount == 1,
            "Cancellation must not erase cells or create a history entry.");
        Input(tool, start, InteractionFlags.WasJustPressed | InteractionFlags.WasJustReleased);
        Check.Require(handler.GetTile(start) == null && history.UndoCount == 2, "A same-frame press and release must commit exactly once.");

        tool.IsErasing = false;
        tool.PlacementRule = new TileDrawingPlacementRule(TileDrawingPlacementMode.MatchingOnly, occupied);
        Input(tool, new Coordinate2(1, 1), InteractionFlags.WasJustPressed | InteractionFlags.WasJustReleased);
        Check.Require(ReferenceEquals(handler.GetTile(new Coordinate2(1, 1)), paint), "Matching-only placement failed.");
        history.Undo();
        Check.Require(ReferenceEquals(handler.GetTile(new Coordinate2(1, 1)), occupied), "Undo must restore the matched definition.");
    }

    /// <summary>Checks that a confirmed flood fill applies only to its connected region in the selected layer.</summary>
    private static void CheckFill()
    {
        var handler = new TestTileHandler(3, 2);
        var wall = new TestTileDefinition("wall");
        handler.SetTile(new Coordinate2(1, 0), wall, 1);
        handler.SetTile(new Coordinate2(1, 1), wall, 1);
        var paint = new TestTileDefinition("paint");
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            LayerIndex = 1,
            Fill = new FloodFill()
        };
        tool.Brush.Tile = paint;
        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Check.Require(tool.Cursor.Changes.Count == 2 && handler.GetTile(Coordinate2.Zero, 1) == null,
            "Fill preview must not modify the active layer.");
        Input(tool, new Coordinate2(2, 1), InteractionFlags.WasJustReleased);
        Check.Require(ReferenceEquals(handler.GetTile(Coordinate2.Zero, 1), paint) &&
            ReferenceEquals(handler.GetTile(Coordinate2.UnitY, 1), paint) &&
            handler.GetTile(new Coordinate2(2, 1), 1) == null && handler.GetTile(Coordinate2.Zero) == null,
            "Fill must remain anchored at the initial cell and preserve other layers.");
        Check.Require(handler.DirectCommitCount == 1, "Fill must be one transaction.");
    }

    /// <summary>Checks selection, copied stamps, layout transforms, overlap-safe movement and rejected area changes.</summary>
    private static void CheckAreas()
    {
        var handler = new TestTileHandler(8, 6);
        var first = new TestTileDefinition("first");
        var second = new TestTileDefinition("second");
        handler.SetTile(Coordinate2.Zero, first);
        handler.SetTile(Coordinate2.UnitX, second);
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f))) { Mode = TileDrawingMode.Select };
        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, Coordinate2.UnitX, InteractionFlags.WasJustReleased);
        Check.Require(tool.Selection is { } selection && selection.Width == 2 && selection.Height == 1,
            "Selection must retain its inclusive bounds.");
        Check.Require(handler.DirectCommitCount == 0 && tool.CopySelection(), "Copying a selection must not modify the map.");
        var copied = tool.Stamp ?? throw new InvalidOperationException("Copy did not produce a stamp.");
        var rotated = copied.RotateClockwise();
        Check.Require(rotated.Size == new Coordinate2(1, 2) &&
            ReferenceEquals(rotated.GetTile(0, 0), first) && ReferenceEquals(rotated.GetTile(0, 1), second),
            "Stamp rotation must rotate the cell layout.");
        Check.Require(ReferenceEquals(copied.FlipHorizontal().GetTile(0, 0), second) &&
            ReferenceEquals(rotated.FlipVertical().GetTile(0, 0), second), "Stamp flipping failed.");

        tool.Mode = TileDrawingMode.Stamp;
        tool.Stamp = rotated;
        var stampPosition = new Coordinate2(4, 1);
        Input(tool, stampPosition, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Check.Require(tool.Cursor.Changes.Count == 2 && handler.GetTile(stampPosition) == null,
            "Stamp preview must be transactional.");
        Input(tool, stampPosition, InteractionFlags.WasJustReleased);
        Check.Require(ReferenceEquals(handler.GetTile(stampPosition), first) &&
            ReferenceEquals(handler.GetTile(new Coordinate2(4, 2)), second), "Stamp contents were not placed correctly.");

        var history = new HistoryService();
        tool.History = history;
        tool.Mode = TileDrawingMode.Move;
        tool.PlacementRule = new TileDrawingPlacementRule(TileDrawingPlacementMode.EmptyOnly);
        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, Coordinate2.UnitX, InteractionFlags.IsPressed);
        Check.Require(tool.Cursor.Changes.Count == 3 && ReferenceEquals(handler.GetTile(Coordinate2.Zero), first),
            "Move preview must represent the overlapping source and destination without mutation.");
        Input(tool, Coordinate2.UnitX, InteractionFlags.WasJustReleased);
        Check.Require(handler.GetTile(Coordinate2.Zero) == null &&
            ReferenceEquals(handler.GetTile(Coordinate2.UnitX), first) &&
            ReferenceEquals(handler.GetTile(new Coordinate2(2, 0)), second), "Overlapping move lost or duplicated tiles.");
        Check.Require(history.UndoCount == 1, "An entire move must be one history operation.");
        history.Undo();
        Check.Require(ReferenceEquals(handler.GetTile(Coordinate2.Zero), first) &&
            ReferenceEquals(handler.GetTile(Coordinate2.UnitX), second) && handler.GetTile(new Coordinate2(2, 0)) == null,
            "Undo must restore both the source and destination of the move.");
        history.Redo();
        Check.Require(ReferenceEquals(handler.GetTile(new Coordinate2(2, 0)), second), "Redo must restore the overlapping move.");

        tool.Mode = TileDrawingMode.Stamp;
        tool.Stamp = rotated;
        tool.PlacementRule = new TileDrawingPlacementRule(TileDrawingPlacementMode.Overwrite);
        handler.BlockedCell = new Coordinate2(6, 4);
        var blocked = new Coordinate2(6, 3);
        Input(tool, blocked, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Check.Require(tool.Cursor.IsPlacementBlocked && tool.Cursor.Changes.Count == 0, "Blocked stamp must reject the entire preview.");
        Input(tool, blocked, InteractionFlags.WasJustReleased);
        Check.Require(tool.LastCommitSucceeded == false && handler.GetTile(blocked) == null && history.UndoCount == 1,
            "Blocked stamps must not commit partially or enter history.");
    }

    /// <summary>Checks transactional selection removal, clipboard preservation and history.</summary>
    private static void CheckSelectionRemoval()
    {
        var handler = new TestTileHandler(6, 4);
        var first = new TestTileDefinition("first");
        var second = new TestTileDefinition("second");
        var history = new HistoryService();
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            Mode = TileDrawingMode.Select,
            History = history
        };

        handler.SetTile(Coordinate2.Zero, first);
        handler.SetTile(Coordinate2.UnitX, second);
        handler.SetTile(Coordinate2.Zero, first, 1);

        Check.Require(!tool.CutSelection() && !tool.DeleteSelection(),
            "Removal without a selection must fail.");

        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);

        Check.Require(!tool.CutSelection() && !tool.DeleteSelection(),
            "Removal during an active selection must fail.");

        Input(tool, Coordinate2.UnitX, InteractionFlags.WasJustReleased);

        Check.Require(tool.CutSelection(), "Cut must remove the completed selection.");
        Check.Require(handler.GetTile(Coordinate2.Zero) == null &&
            handler.GetTile(Coordinate2.UnitX) == null, "Cut must clear the selected cells.");
        Check.Require(ReferenceEquals(handler.GetTile(Coordinate2.Zero, 1), first),
            "Cut must preserve other layers.");
        Check.Require(tool.Selection == null && history.UndoCount == 1,
            "Cut must clear the selection and create exactly one history entry.");

        var clipboard = tool.Stamp ?? throw new InvalidOperationException("Cut did not capture a stamp.");

        Check.Require(ReferenceEquals(clipboard.GetTile(0, 0), first) &&
            ReferenceEquals(clipboard.GetTile(1, 0), second), "Cut must preserve the removed tiles.");

        history.Undo();

        Check.Require(ReferenceEquals(handler.GetTile(Coordinate2.Zero), first) &&
            ReferenceEquals(handler.GetTile(Coordinate2.UnitX), second), "Undo must restore cut tiles.");

        history.Redo();

        Check.Require(handler.GetTile(Coordinate2.Zero) == null &&
            handler.GetTile(Coordinate2.UnitX) == null, "Redo must remove cut tiles again.");

        history.Undo();

        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, Coordinate2.UnitX, InteractionFlags.WasJustReleased);

        handler.BlockedCell = Coordinate2.UnitX;

        Check.Require(!tool.CutSelection() && !tool.DeleteSelection(),
            "A blocked cell must reject the entire removal.");
        Check.Require(ReferenceEquals(handler.GetTile(Coordinate2.Zero), first) &&
            ReferenceEquals(handler.GetTile(Coordinate2.UnitX), second),
            "Rejected removal must preserve every selected tile.");
        Check.Require(ReferenceEquals(tool.Stamp, clipboard) && tool.Selection.HasValue &&
            history.UndoCount == 0, "Rejected removal must preserve clipboard, selection and history.");

        handler.BlockedCell = null;
        tool.MaximumCells = 1;

        Check.Require(!tool.CutSelection() && !tool.DeleteSelection(),
            "An oversized selection must reject removal.");

        tool.MaximumCells = 65536;

        Check.Require(tool.DeleteSelection(), "Delete must remove the completed selection.");
        Check.Require(ReferenceEquals(tool.Stamp, clipboard),
            "Delete must not replace the clipboard.");
        Check.Require(handler.GetTile(Coordinate2.Zero) == null &&
            handler.GetTile(Coordinate2.UnitX) == null && history.UndoCount == 1,
            "Delete must remove all selected tiles in one history action.");

        history.Undo();

        Check.Require(ReferenceEquals(handler.GetTile(Coordinate2.Zero), first) &&
            ReferenceEquals(handler.GetTile(Coordinate2.UnitX), second),
            "Undo must restore deleted tiles.");

        history.Redo();

        Check.Require(handler.GetTile(Coordinate2.Zero) == null &&
            handler.GetTile(Coordinate2.UnitX) == null, "Redo must remove deleted tiles again.");

        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, Coordinate2.UnitX, InteractionFlags.WasJustReleased);

        Check.Require(!tool.CutSelection() && !tool.DeleteSelection() &&
            history.UndoCount == 1 && ReferenceEquals(tool.Stamp, clipboard),
            "An empty selection must not modify history or clipboard.");

        var outside = new Coordinate2(-1, 0);
        Input(tool, outside, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);
        Input(tool, Coordinate2.UnitX, InteractionFlags.WasJustReleased);

        Check.Require(!tool.CutSelection() && !tool.DeleteSelection(),
            "An out-of-bounds selection must reject removal.");
    }

    /// <summary>Verifies programmatic selection, validation and state preservation.</summary>
    private static void CheckProgrammaticSelection()
    {
        var handler = new TestTileHandler(6, 4);
        var history = new HistoryService();
        var tile = new TestTileDefinition("selection");
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            Mode = TileDrawingMode.Select,
            History = history,
            LayerIndex = 1
        };

        handler.SetTile(Coordinate2.Zero, tile, 1);

        Check.Require(tool.SelectArea(Coordinate2.Zero, Coordinate2.Zero),
            "Single-cell selection must succeed.");
        Check.Require(tool.CopySelection(), "The selection must support clipboard capture.");

        var clipboard = tool.Stamp;
        var end = new Coordinate2(5, 3);

        Check.Require(tool.SelectArea(end, Coordinate2.Zero),
            "Reversed corners and empty cells must be accepted.");

        var selection = tool.Selection ??
            throw new InvalidOperationException("Selection was not created.");

        Check.Require(selection.LayerIndex == 1 &&
            selection.TopLeft == Coordinate2.Zero &&
            selection.BottomRight == end &&
            selection.Width == 6 && selection.Height == 4,
            "The selection must normalize its bounds and preserve the active layer.");

        Check.Require(!tool.SelectArea(new Coordinate2(-1, 0), end),
            "Negative coordinates must be rejected.");
        Check.Require(!tool.SelectArea(Coordinate2.Zero, new Coordinate2(6, 4)),
            "Out-of-bounds coordinates must be rejected.");

        tool.MaximumCells = 1;

        Check.Require(!tool.SelectArea(Coordinate2.Zero, end),
            "Oversized selections must be rejected.");

        tool.MaximumCells = 65536;
        tool.LayerIndex = -1;

        Check.Require(!tool.SelectArea(Coordinate2.Zero, Coordinate2.Zero),
            "Negative layer indices must be rejected.");

        tool.LayerIndex = 2;

        Check.Require(!tool.SelectArea(Coordinate2.Zero, Coordinate2.Zero),
            "Unknown layers must be rejected.");

        tool.LayerIndex = 1;

        Check.Require(tool.Selection is { } preserved &&
            preserved.LayerIndex == selection.LayerIndex &&
            preserved.TopLeft == selection.TopLeft &&
            preserved.BottomRight == selection.BottomRight,
            "Rejected selections must preserve the previous selection.");

        Check.Require(ReferenceEquals(tool.Stamp, clipboard) &&
            history.UndoCount == 0 &&
            handler.DirectCommitCount == 0 &&
            handler.HistoryActionCount == 0 &&
            ReferenceEquals(handler.GetTile(Coordinate2.Zero, 1), tile),
            "Selection must not modify clipboard, history or map data.");

        Input(tool, Coordinate2.Zero, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);

        Check.Require(!tool.SelectArea(Coordinate2.Zero, end),
            "Programmatic selection during an active operation must fail.");

        tool.ClearSelection();

        Check.Require(tool.Selection == null && ReferenceEquals(tool.Stamp, clipboard),
            "Clearing the selection must preserve the clipboard.");
    }

    /// <summary>Verifies optional tile property transformations and transactional rejection.</summary>
    private static void CheckPropertyTransformations()
    {
        var handler = new TestTileHandler(5, 5)
        {
            TransformProperties = true
        };
        var history = new HistoryService();
        var original = new TestTileDefinition("original");
        var origin = Coordinate2.Zero;
        var end = new Coordinate2(2, 1);
        var destination = new Coordinate2(1, 0);
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            Mode = TileDrawingMode.Select,
            History = history
        };

        handler.SetTile(origin, original);

        Check.Require(tool.SelectArea(origin, end) && tool.CopySelection(),
            "Property transformation requires a captured selection.");

        var clipboard = tool.Stamp;

        Check.Require(tool.TransformStamp(TileDrawingTransformation.RotateClockwise),
            "Clipboard property transformation must succeed.");
        Check.Require(tool.Stamp is { } transformed &&
            transformed.Size == new Coordinate2(2, 3) &&
            transformed.GetTile(1, 0) is TestTileDefinition tile &&
            tile.Id == "RotateClockwise:0,0:1,0:3,2:2,3",
            "The transformation handler must receive correct coordinates and dimensions.");
        Check.Require(handler.TransformationCount == 1 &&
            ReferenceEquals(handler.GetTile(origin), original) &&
            history.UndoCount == 0,
            "Clipboard transformations must skip empty cells and preserve map and history.");

        var transformedClipboard = tool.Stamp;

        handler.RejectTransformation = true;

        Check.Require(!tool.TransformStamp(TileDrawingTransformation.FlipHorizontal) &&
            ReferenceEquals(tool.Stamp, transformedClipboard),
            "Rejected clipboard transformations must preserve the previous stamp.");
        Check.Require(!tool.TransformSelection(TileDrawingTransformation.RotateClockwise) &&
            ReferenceEquals(handler.GetTile(origin), original) &&
            history.UndoCount == 0,
            "Rejected selection transformations must preserve map and history.");

        handler.RejectTransformation = false;

        Check.Require(tool.TransformSelection(TileDrawingTransformation.RotateClockwise),
            "Selection property transformation must succeed.");
        Check.Require(handler.GetTile(destination) is TestTileDefinition result &&
            result.Id == "RotateClockwise:0,0:1,0:3,2:2,3" &&
            handler.GetTile(origin) == null &&
            history.UndoCount == 1 &&
            ReferenceEquals(tool.Stamp, transformedClipboard),
            "Selection transformations must commit transformed definitions without changing the clipboard.");

        history.Undo();

        Check.Require(ReferenceEquals(handler.GetTile(origin), original) &&
            handler.GetTile(destination) == null,
            "Undo must restore the original tile definition.");

        history.Redo();

        Check.Require(handler.GetTile(destination) is TestTileDefinition restored &&
            restored.Id == "RotateClockwise:0,0:1,0:3,2:2,3",
            "Redo must restore the transformed tile definition.");

        Check.Require(original.Id == "original" &&
            ReferenceEquals(clipboard?.GetTile(0, 0), original),
            "Property transformations must preserve the original definitions.");
    }

    /// <summary>Verifies transactional transformations of rectangular selections.</summary>
    private static void CheckSelectionTransformations()
    {
        foreach (var transformation in Enum.GetValues<TileDrawingTransformation>())
        {
            var handler = new TestTileHandler(6, 6);
            var history = new HistoryService();
            var a = new TestTileDefinition("a");
            var b = new TestTileDefinition("b");
            var c = new TestTileDefinition("c");
            var d = new TestTileDefinition("d");
            var e = new TestTileDefinition("e");
            var origin = new Coordinate2(1, 1);
            var end = new Coordinate2(3, 2);
            var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
            {
                Mode = TileDrawingMode.Select,
                History = history,
                LayerIndex = 1
            };

            handler.SetTile(origin, a, 1);
            handler.SetTile(new Coordinate2(2, 1), b, 1);
            handler.SetTile(new Coordinate2(3, 1), c, 1);
            handler.SetTile(new Coordinate2(1, 2), d, 1);
            handler.SetTile(new Coordinate2(3, 2), e, 1);
            handler.SetTile(origin, e, 0);

            Check.Require(tool.SelectArea(origin, end) && tool.CopySelection(),
                "The transformation source must be captured.");

            var clipboard = tool.Stamp ??
                throw new InvalidOperationException("Clipboard was not created.");
            var expected = clipboard.Transform(transformation);

            Check.Require(tool.TransformSelection(transformation),
                $"Selection transformation {transformation} failed.");
            Check.Require(tool.Selection is { } selection &&
                selection.TopLeft == origin &&
                selection.Width == expected.Size.X &&
                selection.Height == expected.Size.Y &&
                selection.LayerIndex == 1,
                "The transformed selection must retain its anchor and layer.");

            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    var tile = x < expected.Size.X && y < expected.Size.Y
                        ? expected.GetTile(x, y) : null;

                    Check.Require(ReferenceEquals(
                        handler.GetTile(new Coordinate2(origin.X + x, origin.Y + y), 1), tile),
                        "The transformed map contains incorrect tile definitions.");
                }
            }

            Check.Require(ReferenceEquals(tool.Stamp, clipboard) &&
                ReferenceEquals(handler.GetTile(origin, 0), e) &&
                history.UndoCount == 1 &&
                handler.HistoryActionCount == 1 &&
                handler.DirectCommitCount == 0,
                "Transformations must preserve clipboard and other layers and create one history action.");

            history.Undo();

            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    var tile = x < clipboard.Size.X && y < clipboard.Size.Y
                        ? clipboard.GetTile(x, y) : null;

                    Check.Require(ReferenceEquals(
                        handler.GetTile(new Coordinate2(origin.X + x, origin.Y + y), 1), tile),
                        "Undo must restore the original tile layout.");
                }
            }

            history.Redo();

            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    var tile = x < expected.Size.X && y < expected.Size.Y
                        ? expected.GetTile(x, y) : null;

                    Check.Require(ReferenceEquals(
                        handler.GetTile(new Coordinate2(origin.X + x, origin.Y + y), 1), tile),
                        "Redo must restore the transformed tile layout.");
                }
            }
        }

        CheckRejectedTransformations();
    }

    /// <summary>Verifies that invalid transformations preserve the complete editor state.</summary>
    private static void CheckRejectedTransformations()
    {
        var handler = new TestTileHandler(5, 5);
        var history = new HistoryService();
        var tile = new TestTileDefinition("protected");
        var origin = Coordinate2.Zero;
        var end = new Coordinate2(2, 1);
        var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
        {
            Mode = TileDrawingMode.Select,
            History = history
        };

        handler.SetTile(origin, tile);

        Check.Require(!tool.TransformSelection(TileDrawingTransformation.RotateClockwise),
            "Transforming without a selection must fail.");
        Check.Require(tool.SelectArea(origin, end) && tool.CopySelection(),
            "The rejection test requires a captured selection.");

        var clipboard = tool.Stamp;
        var destination = new Coordinate2(1, 2);

        handler.BlockedCell = new Coordinate2(1, 0);

        Check.Require(!tool.TransformSelection(TileDrawingTransformation.RotateClockwise),
            "A blocked destination must reject the entire transformation.");

        handler.BlockedCell = null;
        tool.MaximumCells = 6;

        Check.Require(!tool.TransformSelection(TileDrawingTransformation.RotateClockwise),
            "The complete affected area must respect the cell limit.");

        tool.MaximumCells = 65536;
        handler.SetTile(destination, tile);
        tool.PlacementRule = new TileDrawingPlacementRule(TileDrawingPlacementMode.EmptyOnly);

        Check.Require(!tool.TransformSelection(TileDrawingTransformation.RotateClockwise),
            "Occupied external destinations must respect the placement rule.");

        Check.Require(!tool.TransformSelection((TileDrawingTransformation)999),
            "Undefined transformations must be rejected.");

        Check.Require(tool.Selection is { } selection &&
            selection.TopLeft == origin &&
            selection.BottomRight == end &&
            ReferenceEquals(tool.Stamp, clipboard) &&
            ReferenceEquals(handler.GetTile(origin), tile) &&
            ReferenceEquals(handler.GetTile(destination), tile) &&
            history.UndoCount == 0 &&
            handler.HistoryActionCount == 0,
            "Rejected transformations must preserve map, selection, clipboard and history.");

        tool.PlacementRule = default;

        Check.Require(tool.SelectArea(new Coordinate2(0, 4), new Coordinate2(2, 4)),
            "The boundary test selection must be valid.");
        Check.Require(!tool.TransformSelection(TileDrawingTransformation.RotateClockwise),
            "Transformations outside the map must be rejected.");

        Check.Require(tool.SelectArea(origin, origin) &&
            tool.TransformSelection(TileDrawingTransformation.Rotate180),
            "An unchanged single-cell transformation must succeed.");
        Check.Require(history.UndoCount == 0 && handler.HistoryActionCount == 0,
            "Unchanged transformations must not create history entries.");

        Input(tool, origin, InteractionFlags.WasJustPressed | InteractionFlags.IsPressed);

        Check.Require(!tool.TransformSelection(TileDrawingTransformation.FlipHorizontal),
            "Transformations during an active interaction must be rejected.");

        tool.ClearSelection();
    }

    /// <summary>Verifies all geometric stamp transformations and their inverse operations.</summary>
    private static void CheckStampTransformations()
    {
        var a = new TestTileDefinition("a");
        var b = new TestTileDefinition("b");
        var c = new TestTileDefinition("c");
        var d = new TestTileDefinition("d");
        var e = new TestTileDefinition("e");
        var size = new Coordinate2(3, 2);
        var rotatedSize = new Coordinate2(2, 3);
        var stamp = new TileDrawingStamp(size, [a, b, c, d, null, e]);

        RequireStamp(stamp.RotateClockwise(), rotatedSize, [d, a, null, b, e, c]);
        RequireStamp(stamp.RotateCounterclockwise(), rotatedSize, [c, e, b, null, a, d]);
        RequireStamp(stamp.Rotate180(), size, [e, null, d, c, b, a]);
        RequireStamp(stamp.FlipHorizontal(), size, [c, b, a, e, null, d]);
        RequireStamp(stamp.FlipVertical(), size, [d, null, e, a, b, c]);

        RequireStamp(stamp.RotateClockwise().RotateCounterclockwise(), size, [a, b, c, d, null, e]);
        RequireStamp(stamp.Rotate180().Rotate180(), size, [a, b, c, d, null, e]);
        RequireStamp(stamp.FlipHorizontal().FlipHorizontal(), size, [a, b, c, d, null, e]);
        RequireStamp(stamp.FlipVertical().FlipVertical(), size, [a, b, c, d, null, e]);
        RequireStamp(stamp, size, [a, b, c, d, null, e]);

        var single = new TileDrawingStamp(new Coordinate2(1, 1), [a]);

        RequireStamp(single.RotateClockwise(), single.Size, [a]);
        RequireStamp(single.RotateCounterclockwise(), single.Size, [a]);
        RequireStamp(single.Rotate180(), single.Size, [a]);
        RequireStamp(single.FlipHorizontal(), single.Size, [a]);
        RequireStamp(single.FlipVertical(), single.Size, [a]);
    }

    /// <summary>Verifies the dimensions and row-major contents of a transformed stamp.</summary>
    /// <param name="stamp">The stamp to verify.</param>
    /// <param name="size">The expected dimensions.</param>
    /// <param name="expected">The expected tile definitions, including empty cells.</param>
    private static void RequireStamp(TileDrawingStamp stamp, Coordinate2 size,
        TestTileDefinition?[] expected)
    {
        Check.Require(stamp.Size == size, "Transformed stamp dimensions are incorrect.");

        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
                Check.Require(ReferenceEquals(stamp.GetTile(x, y), expected[y * size.X + x]),
                    $"Unexpected transformed tile at ({x}, {y}).");
        }
    }

    /// <summary>Submits an input frame to the graphics-independent tool interaction path.</summary>
    /// <param name="tool">The tool to update.</param>
    /// <param name="cell">The current grid cell, or null outside the viewport.</param>
    /// <param name="action">The primary action flags.</param>
    private static void Input(TileDrawingTool tool, Coordinate2? cell, InteractionFlags action)
    {
        tool.ProcessInput(new ToolInteractions { Action = action }, cell);
    }
}

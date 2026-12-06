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
        Console.WriteLine("Interaction and history checks passed.");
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

    /// <summary>Submits an input frame to the graphics-independent tool interaction path.</summary>
    /// <param name="tool">The tool to update.</param>
    /// <param name="cell">The current grid cell, or null outside the viewport.</param>
    /// <param name="action">The primary action flags.</param>
    private static void Input(TileDrawingTool tool, Coordinate2? cell, InteractionFlags action)
    {
        tool.ProcessInput(new ToolInteractions { Action = action }, cell);
    }
}

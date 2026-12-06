# Tile Drawing Tool

[Deutsch](tile_drawing_tool_DE.md)

The Toolkit component `TileDrawingTool` is a reusable editor tool for an orthogonal tile grid. It does not own the map, tile assets, serialization, AutoTile rules, shaders or history. Those responsibilities remain with the application.

## Integration

Implement `ITileDrawingHandler` against the active document. `TryGetTile` must distinguish a valid empty cell (true, null) from an unavailable cell (false). `CanApplyChange` checks application constraints without writing data. `TryApplyChanges` must apply the accepted list atomically or return false without changing the map. Tile definitions are references to application-owned data, not runtime objects.

Create and register the tool in the existing tool component (`ToolComponentBase.Tools`). Supply the application-owned handler and grid. The following fragment assumes an existing handler and selected tile definition:

```csharp
var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
{
    LayerIndex = 0,
    Shape = new Sachssoft.Engine.Components.Tools.TileDrawing.Shapes.Rectangle { IsFilled = true }
};
tool.Brush.Tile = selectedDefinition;
tool.Brush.Density = 0.5f;
```

The main tool types are in `Sachssoft.Engine.Components.Tools`; the geometry value types are in `Sachssoft.Engine`. Shapes are in `Sachssoft.Engine.Components.Tools.TileDrawing.Shapes` and fills in `Sachssoft.Engine.Components.Tools.TileDrawing.Fills`.

Use the existing `ToolInteractions` and `ApplyInteractions` input route: Action draws or confirms, Context picks a tile in draw mode, and Cancel aborts an operation. Feed the original interaction flags including press and release transitions; the tool does not read hard-coded keyboard bindings. Configure the active camera and layer from the editor. Cancel an active operation before switching documents or disabling the tool. A stroke captures its layer at the beginning.

The grid defaults to an origin and normalized pivot of zero. It supports non-square tiles and negative cell coordinates. An application that edits transformed groups must convert viewport/world coordinates into the appropriate grid coordinate system; the grid itself is orthogonal.

## Drawing and fills

| Shape | Behavior |
|---|---|
| Pencil | Continuous freehand stroke |
| Line | Grid-rasterized line |
| Rectangle, Circle, Ellipse, Triangle | Filled or outline using `IsFilled` |
| Polygon | Application-supplied intermediate vertices via `Vertices`, filled or outline |

Circle uses the larger drag axis. Polygon vertex editing is an application UI responsibility. Set `Fill` to null to use the current shape.

Implement `ITileDrawingFillHandler` to enable `FloodFill`, `BoundaryFill` and `ReplaceAll`. Tile matching must be stable, reflexive and symmetric. Enumerate only a finite set of valid cells for the requested layer. Flood and boundary fills support optional diagonal connectivity. A null boundary definition represents an empty boundary. Fills are anchored at the first clicked cell; optional hover previews are disabled by default.

`MaximumSearchCells` bounds fill traversal (default 1,000,000). `MaximumCells` bounds drawing workload and generated changes (default 65,536). Excessive operations are rejected rather than committed partially. For large worlds supply finite working regions.

## Brush

- `Tile`: selected definition; `Pattern`: repeating layout with null gaps; `RandomTiles`: alternatives. Pattern takes precedence.
- `Density`: fraction from 0 to 1; zero paints nothing and one accepts every candidate. A density of 0.5 produces deterministic scattered coverage, not transparency or an exact quota.
- `Size`, `Spacing`, `Scatter`: cell-based footprint, sampling interval and random offset.
- `Falloff`: fraction from 0 to 1, controlling coverage toward the footprint edge.
- `MirrorHorizontal`, `MirrorVertical`, `MirrorCenter`: reflected cells using the same chosen tile.
- `RandomSeed`: optional fixed seed; preview and commit use the same operation seed.
- `IsErasing` on the tool removes tiles independently of tile selection.

Fill search is independent of brush density, spacing and pattern sampling; brush size, scatter and falloff do not expand fill regions. Mirroring may add reflected copies. Context picking in draw mode selects a single tile and resets pattern/random alternatives.

## Selection, stamps and movement

`Mode = TileDrawingMode.Select` selects an inclusive rectangular area. `CopySelection()` captures the selected definitions into `Stamp` without changing the document. Use `TileDrawingMode.Stamp` to place this layout. Assign the result of `RotateClockwise()`, `FlipHorizontal()` or `FlipVertical()` back to `Stamp` to transform it. These operations change cell positions, not tile orientation metadata. `SkipEmptyStampCells` defaults to true.

`TileDrawingMode.Move` moves the selection within its layer. Source cells and destination cells form one atomic change set, including overlapping moves. Blocked movement or stamp placement is rejected as a whole. Use `ClearSelection()` and `CancelDrawing()` to reset the corresponding state.

## Placement and history

Set `PlacementRule` to a `TileDrawingPlacementRule` with `Overwrite`, `EmptyOnly` or `MatchingOnly` (with the matching definition) from `TileDrawingPlacementMode`. Placement rules filter destination painting; removal is validated by the handler. Moving into the original selection considers those source cells vacated.

For undo/redo, implement `ITileDrawingHistoryHandler.TryCreateHistoryAction` and assign the editor's existing `HistoryService` to `tool.History`. Creating an action must not change the document; capture the before and after values and any dependent application changes, including AutoTile side effects. Let the history service execute the action once. Do not separately record the same operation. Without history integration the handler applies changes directly.

`LastCommitSucceeded` reports the latest attempted commit for the active mode.

## Preview and rendering

The map is not modified during preview. `Cursor.Changes` is a live read-only list of accepted changes; copy it when retaining a snapshot. Customize cursor colors, outlines and invalid feedback. Subscribe to `DrawingCursor` and call `cursor.Draw(batch)` with a scene-owned, correctly begun `ShapeBatch`. The scene supplies its shader, camera, graphics state and batch lifetime. The tool creates no shader or SpriteBatch. The application may draw actual tile previews using the same changes.

AutoTile, layers, project format, project asset resolution and edit commands remain application-specific.

## Regression checks

From the repository root:

```powershell
dotnet run --project .\Tests\TileDrawingTool\TileDrawingTool.Tests.csproj -c Debug
```

The standalone checks exercise geometry, brushes, fills, input, atomic changes, placement, selection, stamps and history without creating a graphics device. Real viewport rendering, device input and performance require separate integration tests.

Generic sets and dictionaries compare Coordinate2 values through IEquatable<Coordinate2>, avoiding boxed equality calls. Component equality, operators, hashes and stored coordinate values retain their existing meaning. For repeatable fill measurements, run the regression executable in Release with --performance; it checks map sizes from 128 � 128 through 512 � 512 without modifying tile data.

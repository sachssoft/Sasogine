using Sachssoft.Engine;
using Sachssoft.Engine.Components.Services;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.World.Tiles;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Provides a finite two-layer map and atomic history actions without graphics resources.</summary>
internal sealed class TestTileHandler : ITileDrawingFillHandler, ITileDrawingMultiLayerHandler, ITileDrawingTransformationHandler
{
    /// <summary>The map definitions indexed by layer, row and column.</summary>
    private readonly ITileDefinition?[,,] _tiles;

    /// <summary>Initializes an empty two-layer test map.</summary>
    /// <param name="width">The number of columns.</param>
    /// <param name="height">The number of rows.</param>
    public TestTileHandler(int width, int height)
    {
        _tiles = new ITileDefinition?[2, height, width];
    }

    /// <summary>Gets or sets the cell whose changes should be rejected on either layer.</summary>
    public Coordinate2? BlockedCell
    {
        get;
        set;
    }

    /// <summary>Gets or sets the optional specific layer whose blocked cell is rejected.</summary>
    public int? BlockedLayer
    {
        get;
        set;
    }

    /// <summary>Gets the number of direct commits performed without history.</summary>
    public int DirectCommitCount
    {
        get;
        private set;
    }

    /// <summary>Gets the number of prepared history actions.</summary>
    public int HistoryActionCount
    {
        get;
        private set;
    }

    /// <summary>Gets or sets whether property transformations should be rejected.</summary>
    public bool RejectTransformation
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether transformed definitions should contain destination coordinates.</summary>
    public bool TransformProperties
    {
        get;
        set;
    }

    /// <summary>Gets the number of requested tile property transformations.</summary>
    public int TransformationCount
    {
        get;
        private set;
    }

    /// <inheritdoc/>
    public bool TryTransformTile(ITileDefinition tile, TileDrawingTransformation transformation,
        Coordinate2 sourceCell, Coordinate2 destinationCell, Coordinate2 sourceSize,
        Coordinate2 destinationSize, [NotNullWhen(true)] out ITileDefinition? result)
    {
        TransformationCount++;
        result = null;

        if (RejectTransformation)
            return false;

        result = TransformProperties
            ? new TestTileDefinition($"{transformation}:{sourceCell.X},{sourceCell.Y}:{destinationCell.X},{destinationCell.Y}:{sourceSize.X},{sourceSize.Y}:{destinationSize.X},{destinationSize.Y}")
            : tile;

        return true;
    }

    /// <inheritdoc/>
    public int LayerCount => _tiles.GetLength(0);

    /// <summary>Gets the bounds of the test map.</summary>
    public Coordinate2 Size => new(_tiles.GetLength(2), _tiles.GetLength(1));

    /// <summary>Assigns test fixture data before an operation.</summary>
    /// <param name="cell">The coordinate to change.</param>
    /// <param name="tile">The fixture definition, or null.</param>
    /// <param name="layer">The fixture layer.</param>
    public void SetTile(Coordinate2 cell, ITileDefinition? tile, int layer = 0)
    {
        _tiles[layer, cell.Y, cell.X] = tile;
    }

    /// <summary>Reads a fixture tile from the map.</summary>
    /// <param name="cell">The cell to read.</param>
    /// <param name="layer">The layer to read.</param>
    /// <returns>The tile definition, or null if empty.</returns>
    public ITileDefinition? GetTile(Coordinate2 cell, int layer = 0)
    {
        return _tiles[layer, cell.Y, cell.X];
    }

    /// <inheritdoc/>
    public bool TryGetTile(int layerIndex, Coordinate2 cell, out ITileDefinition? tile)
    {
        if ((uint)layerIndex >= 2u || (uint)cell.X >= (uint)Size.X || (uint)cell.Y >= (uint)Size.Y)
        {
            tile = null;
            return false;
        }

        tile = GetTile(cell, layerIndex);
        return true;
    }

    /// <inheritdoc/>
    public bool CanApplyChange(TileDrawingContext context, TileDrawingChange change)
    {
        return (BlockedCell != change.Cell || BlockedLayer.HasValue && BlockedLayer != context.LayerIndex) &&
            TryGetTile(context.LayerIndex, change.Cell, out _);
    }

    /// <inheritdoc/>
    public bool TryApplyChanges(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes)
    {
        if (!changes.All(change => CanApplyChange(context, change)))
            return false;

        Apply(context.LayerIndex, changes);
        DirectCommitCount++;
        return true;
    }

    /// <inheritdoc/>
    public bool TilesMatch(ITileDefinition? first, ITileDefinition? second)
    {
        return ReferenceEquals(first, second) ||
            first is TestTileDefinition a && second is TestTileDefinition b && a.Id == b.Id;
    }

    /// <inheritdoc/>
    public IEnumerable<Coordinate2> EnumerateCells(int layerIndex)
    {
        if ((uint)layerIndex >= 2u)
            yield break;

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
                yield return new Coordinate2(x, y);
        }
    }

    /// <inheritdoc/>
    public bool TryCreateHistoryAction(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes,
        [NotNullWhen(true)] out HistoryAction? action)
    {
        action = null;

        if (!changes.All(change => CanApplyChange(context, change)))
            return false;

        var after = changes.ToArray();
        var before = after.Select(change => new TileDrawingChange(change.Cell,
            GetTile(change.Cell, context.LayerIndex))).ToArray();
        HistoryActionCount++;
        action = new HistoryAction(
            () => Apply(context.LayerIndex, after),
            () => Apply(context.LayerIndex, before),
            context.Mode.ToString());
        return true;
    }

    /// <inheritdoc/>
    public bool CanApplyLayerChanges(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes)
        => changes.All(change => change.LayerIndex is int layer &&
            CanApplyChange(new TileDrawingContext(layer, context.Start, context.End, context.Seed), change));

    /// <inheritdoc/>
    public bool TryCreateLayerHistoryAction(TileDrawingContext context, IReadOnlyList<TileDrawingChange> changes,
        [NotNullWhen(true)] out HistoryAction? action)
    {
        action = null;

        if (!CanApplyLayerChanges(context, changes))
            return false;

        var after = changes.ToArray();
        var before = after.Select(change => new TileDrawingChange(change.LayerIndex!.Value, change.Cell,
            GetTile(change.Cell, change.LayerIndex!.Value))).ToArray();
        HistoryActionCount++;
        action = new HistoryAction(() => ApplyLayers(after), () => ApplyLayers(before), context.Mode.ToString());
        return true;
    }

    /// <summary>Applies a validated snapshot with explicit layer indices.</summary>
    /// <param name="changes">The captured layered cell definitions.</param>
    private void ApplyLayers(IReadOnlyList<TileDrawingChange> changes)
    {
        foreach (var change in changes)
            SetTile(change.Cell, change.Tile, change.LayerIndex!.Value);
    }

    /// <summary>Applies an immutable snapshot of already validated test changes.</summary>
    /// <param name="layer">The target layer.</param>
    /// <param name="changes">The captured cell definitions.</param>
    private void Apply(int layer, IReadOnlyList<TileDrawingChange> changes)
    {
        foreach (var change in changes)
            SetTile(change.Cell, change.Tile, layer);
    }
}

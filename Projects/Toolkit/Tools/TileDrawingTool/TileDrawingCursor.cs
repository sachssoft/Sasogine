using Microsoft.Xna.Framework;
using Sachssoft.Engine.Graphics.Brushes;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Presents the exact pending tile changes as a grid-aligned drawing preview.
/// </summary>
/// <remarks>
/// The cursor does not create or own a shader, batch, material or graphics device.
/// Submit its geometry to the scene's already begun shape batch, or render
/// the supplied changes with an application-owned tile preview renderer.
/// </remarks>
public sealed class TileDrawingCursor
{
    /// <summary>The pending changes shared with the drawing tool.</summary>
    private readonly List<TileDrawingChange> _changes = new();

    /// <summary>The read-only view of the pending changes.</summary>
    private readonly ReadOnlyCollection<TileDrawingChange> _readOnlyChanges;

    /// <summary>The reusable pen for the active cell outline.</summary>
    private readonly Pen _outlinePen;

    /// <summary>The reusable brush for preview cells.</summary>
    private readonly SolidColorBrush _fillBrush = new(Color.White);

    /// <summary>The reusable brush for the active cell outline.</summary>
    private readonly SolidColorBrush _outlineBrush = new(Color.White);

    /// <summary>Initializes a cursor with an empty preview.</summary>
    public TileDrawingCursor()
    {
        _readOnlyChanges = _changes.AsReadOnly();
        _outlinePen = new Pen(_outlineBrush);
    }

    /// <summary>Gets the accepted pending changes in traversal order.</summary>
    public IReadOnlyList<TileDrawingChange> Changes => _readOnlyChanges;

    /// <summary>Gets the grid used by the current preview.</summary>
    public TileDrawingGrid? Grid
    {
        get;
        internal set;
    }

    /// <summary>Gets the active cell, or null when the cursor is outside the viewport.</summary>
    public Coordinate2? Cell
    {
        get;
        internal set;
    }

    /// <summary>Gets the rectangle shown by the selection or area placement preview.</summary>
    public TileDrawingSelection? Selection
    {
        get;
        internal set;
    }

    /// <summary>Gets whether any destination or source cell prevents the entire area operation.</summary>
    public bool IsPlacementBlocked
    {
        get;
        internal set;
    }

    /// <summary>Gets whether the requested preview exceeds the operation's cell limit.</summary>
    public bool IsLimitExceeded
    {
        get;
        internal set;
    }

    /// <summary>Gets or sets the translucent placement preview color.</summary>
    public Color Color
    {
        get;
        set;
    } = new Color(40, 100, 160, 112);

    /// <summary>Gets or sets the translucent removal preview color.</summary>
    public Color EraseColor
    {
        get;
        set;
    } = new Color(150, 45, 45, 112);

    /// <summary>Gets or sets the active cell outline color.</summary>
    public Color OutlineColor
    {
        get;
        set;
    } = Color.DodgerBlue;

    /// <summary>Gets or sets the rectangular selection outline color.</summary>
    public Color SelectionColor
    {
        get;
        set;
    } = Color.Orange;

    /// <summary>Gets or sets the outline color for blocked or oversized operations.</summary>
    public Color InvalidColor
    {
        get;
        set;
    } = Color.Red;

    /// <summary>Gets or sets the active cell stroke width in world units.</summary>
    public float OutlineThickness
    {
        get;
        set;
    } = 1f;

    /// <summary>
    /// Submits the preview geometry to an externally begun shape batch.
    /// </summary>
    /// <param name="batch">The active batch configured by the rendering scene.</param>
    public void Draw(ShapeBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);

        if (Grid is not { } grid)
            return;

        if (Cell.HasValue)
        {
            foreach (var change in _changes)
            {
                _fillBrush.Color = change.Tile == null ? EraseColor : Color;
                batch.AddFillRectangle(grid.GetCellBounds(change.Cell), _fillBrush);
            }
        }

        if (!float.IsFinite(OutlineThickness) || OutlineThickness <= 0f)
            return;

        bool invalid = IsLimitExceeded || IsPlacementBlocked;
        _outlinePen.Thickness = OutlineThickness;

        if (Selection is { } selection)
        {
            Bounds2 start = grid.GetCellBounds(selection.TopLeft);
            Bounds2 end = grid.GetCellBounds(selection.BottomRight);
            _outlineBrush.Color = invalid ? InvalidColor : SelectionColor;
            batch.AddStrokeRectangle(new Bounds2(start.Left, start.Top,
                end.Right - start.Left, end.Bottom - start.Top), _outlinePen);
        }

        if (Cell is { } cell)
        {
            _outlineBrush.Color = invalid ? InvalidColor : OutlineColor;
            batch.AddStrokeRectangle(grid.GetCellBounds(cell), _outlinePen);
        }
    }

    /// <summary>Appends an accepted change to the preview.</summary>
    /// <param name="change">The proposed cell change.</param>
    internal void Add(TileDrawingChange change) => _changes.Add(change);

    /// <summary>Discards pending preview changes and clears the invalid-operation indicators.</summary>
    internal void Clear()
    {
        _changes.Clear();
        IsLimitExceeded = false;
        IsPlacementBlocked = false;
    }
}

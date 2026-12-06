using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Components.Tools;

namespace Sachssoft.Sasogine.SelectionToolTests;

/// <summary>Provides a selection definition without optional skew support.</summary>
internal class TestSelectionDefinition : ISelectionMovable2Definition, ISelectionResizable2Definition,
    ISelectionScalable2Definition, ISelectionRotatable2Definition
{
    /// <inheritdoc/>
    public bool IsSelected { get; set; } = true;

    /// <inheritdoc/>
    public bool IsLocked { get; set; }

    /// <inheritdoc/>
    public Point2 Position { get; set; } = new Point2(13f, 17f);

    /// <inheritdoc/>
    public Size2 Size { get; set; } = new Size2(80f, 60f);

    /// <inheritdoc/>
    public Vector2 Scale { get; set; } = new Vector2(1.3f, .75f);

    /// <inheritdoc/>
    public float Rotation { get; set; } = .4f;

    /// <inheritdoc/>
    public Point2 RotationPivot { get; set; } = new Point2(.2f, .8f);
}

using Microsoft.Xna.Framework;
using Sachssoft.Engine.Components.Tools;

namespace Sachssoft.Sasogine.SelectionToolTests;

/// <summary>Provides a selection definition with optional skew support.</summary>
internal sealed class SkewSelectionDefinition : TestSelectionDefinition, ISelectionSkewable2Definition
{
    /// <inheritdoc/>
    public Vector2 Skew { get; set; } = new Vector2(.25f, -.15f);
}

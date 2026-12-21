namespace Sachssoft.Engine.Components.Tools;

/// <summary>Defines the geometric transformations supported by tile drawing selections and stamps.</summary>
public enum TileDrawingTransformation
{
    /// <summary>Rotates the tile layout 90 degrees clockwise.</summary>
    RotateClockwise,

    /// <summary>Rotates the tile layout 90 degrees counterclockwise.</summary>
    RotateCounterclockwise,

    /// <summary>Rotates the tile layout 180 degrees.</summary>
    Rotate180,

    /// <summary>Reverses the tile layout from left to right.</summary>
    FlipHorizontal,

    /// <summary>Reverses the tile layout from top to bottom.</summary>
    FlipVertical
}

namespace Sachssoft.Engine.Components.Tools;

/// <summary>Defines the interaction mode of the tile drawing tool.</summary>
public enum TileDrawingMode
{
    /// <summary>Draws or erases using the selected shape or fill and brush.</summary>
    Draw,

    /// <summary>Selects a rectangular area without changing the map.</summary>
    Select,

    /// <summary>Places a previously captured or application-supplied stamp.</summary>
    Stamp,

    /// <summary>Moves the selected rectangle within its active layer.</summary>
    Move
}

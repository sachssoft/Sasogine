namespace Sachssoft.Engine.Components.Tools;

/// <summary>Defines which existing cells may receive a tile drawing change.</summary>
public enum TileDrawingPlacementMode
{
    /// <summary>Allows both empty and occupied destination cells.</summary>
    Overwrite,

    /// <summary>Restricts changes to empty destination cells.</summary>
    EmptyOnly,

    /// <summary>Restricts changes to occupied destination cells.</summary>
    OccupiedOnly,

    /// <summary>Restricts changes to cells matching the configured tile definition.</summary>
    MatchingOnly
}

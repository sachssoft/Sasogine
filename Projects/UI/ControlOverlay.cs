namespace Sachssoft.Engine.Controls;

/// <summary>Retains the ownership, placement and focus information for a committed workspace overlay.</summary>
/// <param name="Control">The overlay root.</param>
/// <param name="Placement">The explicitly requested workspace bounds.</param>
/// <param name="Modal">Whether the overlay restricts interaction to its scope.</param>
/// <param name="Popup">Whether the overlay participates in popup dismissal.</param>
/// <param name="Owner">The optional logical owner or placement anchor.</param>
/// <param name="PreviousFocus">The focused control to restore on closing.</param>
/// <param name="Closed">The optional completion callback.</param>
/// <param name="Anchored">Whether placement follows the visual bounds of the owner.</param>
/// <param name="MatchOwnerWidth">Whether the overlay uses the visual width of the anchor.</param>
internal sealed record ControlOverlay(Control Control, Bounds2 Placement, bool Modal, bool Popup, Control? Owner, Control? PreviousFocus, Action? Closed, bool Anchored = false, bool MatchOwnerWidth = false);

namespace Sachssoft.Engine.Services.Platform;

/// <summary>
/// Provides the safe content area of the native game window.
/// </summary>
/// <remarks>
/// Insets use the same coordinate units as the native game client bounds.
/// They may differ from physical display pixels or graphics backbuffer pixels.
/// Values may change when the window size, display orientation, display scale
/// or system user interface changes.
/// </remarks>
public interface ISafeAreaService
{
    /// <summary>
    /// Attempts to retrieve the current safe area insets.
    /// </summary>
    /// <param name="insets">
    /// The non-negative distances from the client area's left, top, right
    /// and bottom edges.
    /// </param>
    /// <returns>
    /// True if the current safe area is available; otherwise, false.
    /// </returns>
    bool TryGetInsets(out PixelInsets2 insets);
}

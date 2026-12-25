using System;

namespace Sachssoft.Engine.Services.Platform;

/// <summary>
/// Provides the default safe area for windows without additional safe area restrictions.
/// </summary>
public sealed class DefaultSafeAreaService : ISafeAreaService
{
    /// <inheritdoc/>
    public bool TryGetInsets(out PixelInsets2 insets)
    {
        insets = PixelInsets2.Zero;
        return OperatingSystem.IsWindows() || OperatingSystem.IsLinux();
    }
}

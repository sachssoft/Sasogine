using Microsoft.Xna.Framework;
using Sachssoft.Engine.Services.Platform;
using System;

namespace Sachssoft.Engine.Platform.MacOs;

/// <summary>Provides native safe area insets for a macOS SDL game window.</summary>
public sealed class MacOsSafeAreaService : ISafeAreaService, IPlatformInitializable
{
    /// <summary>Stores the active game instance.</summary>
    private Game? _game;

    /// <inheritdoc/>
    public void Initialize(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }

    /// <inheritdoc/>
    public bool TryGetInsets(out PixelInsets2 insets)
    {
        insets = PixelInsets2.Zero;

        if (!OperatingSystem.IsMacOSVersionAtLeast(11) || _game is null)
            return false;

        MacOsWindowNative.EdgeInsets native;

        try
        {
            if (!MacOsWindowNative.TryGetSafeArea(_game.Window.Handle, out native))
                return false;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }

        if (!double.IsFinite(native.Left) || !double.IsFinite(native.Top) ||
            !double.IsFinite(native.Right) || !double.IsFinite(native.Bottom))
            return false;

        insets = new PixelInsets2(
            ToClientUnits(native.Left),
            ToClientUnits(native.Top),
            ToClientUnits(native.Right),
            ToClientUnits(native.Bottom));

        return true;
    }

    /// <summary>Converts a Cocoa point distance into SDL client coordinate units.</summary>
    /// <param name="value">The native point distance.</param>
    /// <returns>The non-negative distance rounded up to whole client units.</returns>
    private static int ToClientUnits(double value) =>
        (int)Math.Ceiling(Math.Max(0, value));
}

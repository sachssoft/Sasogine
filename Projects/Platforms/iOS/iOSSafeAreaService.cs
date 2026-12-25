using Foundation;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Services.Platform;
using System;
using UIKit;

namespace Sachssoft.Engine.Platform.iOS;

/// <summary>Provides native safe area insets for the iOS game view.</summary>
public sealed class iOSSafeAreaService : ISafeAreaService, IPlatformInitializable
{
    /// <summary>Stores the native game view controller.</summary>
    private UIViewController? _viewController;

    /// <inheritdoc/>
    public void Initialize(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _viewController = game.Services.GetService(typeof(UIViewController)) as UIViewController;
    }

    /// <inheritdoc/>
    public bool TryGetInsets(out PixelInsets2 insets)
    {
        insets = PixelInsets2.Zero;

        if (!NSThread.IsMain ||
            _viewController?.View is not { Window: not null } view)
            return false;

        var safe = view.SafeAreaInsets;
        double scale = (double)view.ContentScaleFactor;

        if (!double.IsFinite(scale) || scale <= 0 ||
            view.Bounds.Width <= 0 || view.Bounds.Height <= 0)
            return false;

        insets = new PixelInsets2(
            ToPixels((double)safe.Left, scale),
            ToPixels((double)safe.Top, scale),
            ToPixels((double)safe.Right, scale),
            ToPixels((double)safe.Bottom, scale));

        return true;
    }

    /// <summary>Converts a native point distance into client pixels.</summary>
    /// <param name="value">The native point distance.</param>
    /// <param name="scale">The native view content scale.</param>
    /// <returns>The non-negative distance rounded up to whole pixels.</returns>
    private static int ToPixels(double value, double scale) =>
        (int)Math.Ceiling(Math.Max(0, value) * scale);
}

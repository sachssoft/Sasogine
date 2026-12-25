using Android.Views;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Services.Platform;
using System;

namespace Sachssoft.Engine.Platform.Android;

/// <summary>Provides native safe area insets for the Android game view.</summary>
public sealed class AndroidSafeAreaService : ISafeAreaService, IPlatformInitializable
{
    /// <summary>Defines the minimum interval between native refresh requests in milliseconds.</summary>
    private const long RefreshInterval = 50;

    /// <summary>Stores the active game instance.</summary>
    private Game? _game;

    /// <summary>Synchronizes access to the cached native safe area.</summary>
    private readonly object _sync = new();

    /// <summary>Stores the latest native safe area insets.</summary>
    private PixelInsets2 _cachedInsets;

    /// <summary>Indicates whether the cached insets are available.</summary>
    private bool _hasInsets;

    /// <summary>Indicates whether a native refresh is pending.</summary>
    private bool _refreshPending;

    /// <summary>Stores the earliest time for the next native refresh.</summary>
    private long _nextRefresh;

    /// <summary>Stores the client dimensions associated with the cached insets.</summary>
    private Point _clientSize;

    /// <summary>Identifies the current client geometry generation.</summary>
    private long _generation;

    /// <summary>Identifies the generation associated with the pending refresh.</summary>
    private long _refreshGeneration;

    /// <summary>Stores the native root view position.</summary>
    private readonly int[] _rootPosition = new int[2];

    /// <summary>Stores the native game view position.</summary>
    private readonly int[] _viewPosition = new int[2];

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

        if (_game?.Services.GetService(typeof(View)) is not View view)
            return false;

        Rectangle client = _game.Window.ClientBounds;
        var size = new Point(client.Width, client.Height);
        long now = Environment.TickCount64;

        lock (_sync)
        {
            if (_clientSize != size)
            {
                _clientSize = size;
                _generation++;
                _cachedInsets = PixelInsets2.Zero;
                _hasInsets = false;
                _nextRefresh = 0;
            }

            if (!_refreshPending && now >= _nextRefresh)
            {
                _refreshPending = true;
                _refreshGeneration = _generation;
                _nextRefresh = now + RefreshInterval;

                if (!view.Post(RefreshInsets))
                    _refreshPending = false;
            }

            insets = _cachedInsets;
            return _hasInsets;
        }
    }

    /// <summary>Refreshes the cached safe area on the native UI thread.</summary>
    private void RefreshInsets()
    {
        try
        {
            PixelInsets2 insets = PixelInsets2.Zero;
            bool available = _game?.Services.GetService(typeof(View)) is View view &&
                TryReadInsets(view, out insets);

            lock (_sync)
            {
                if (_refreshGeneration == _generation)
                {
                    _cachedInsets = insets;
                    _hasInsets = available;
                }
            }
        }
        finally
        {
            lock (_sync)
                _refreshPending = false;
        }
    }

    /// <summary>Attempts to read the current native window restrictions.</summary>
    /// <param name="view">The native game view.</param>
    /// <param name="insets">The resulting game-view-relative insets.</param>
    /// <returns>True when native window insets are available.</returns>
    private bool TryReadInsets(View view, out PixelInsets2 insets)
    {
        insets = PixelInsets2.Zero;

        if (view.Width <= 0 || view.Height <= 0 ||
            view.RootWindowInsets is not { } nativeInsets)
            return false;

        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var safe = nativeInsets.GetInsets(
                WindowInsets.Type.SystemBars() |
                WindowInsets.Type.DisplayCutout() |
                WindowInsets.Type.SystemGestures());

            insets = GetViewInsets(view, safe.Left, safe.Top, safe.Right, safe.Bottom);
            return true;
        }

        int left = nativeInsets.SystemWindowInsetLeft;
        int top = nativeInsets.SystemWindowInsetTop;
        int right = nativeInsets.SystemWindowInsetRight;
        int bottom = nativeInsets.SystemWindowInsetBottom;

        if (OperatingSystem.IsAndroidVersionAtLeast(28) &&
            nativeInsets.DisplayCutout is { } cutout)
        {
            left = Math.Max(left, cutout.SafeInsetLeft);
            top = Math.Max(top, cutout.SafeInsetTop);
            right = Math.Max(right, cutout.SafeInsetRight);
            bottom = Math.Max(bottom, cutout.SafeInsetBottom);
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            var gestures = nativeInsets.SystemGestureInsets;

            left = Math.Max(left, gestures.Left);
            top = Math.Max(top, gestures.Top);
            right = Math.Max(right, gestures.Right);
            bottom = Math.Max(bottom, gestures.Bottom);
        }

        insets = GetViewInsets(view, left, top, right, bottom);
        return true;
    }

    /// <summary>Converts window-relative insets into game-view-relative insets.</summary>
    /// <param name="view">The native game view.</param>
    /// <param name="left">The left window inset.</param>
    /// <param name="top">The top window inset.</param>
    /// <param name="right">The right window inset.</param>
    /// <param name="bottom">The bottom window inset.</param>
    /// <returns>The remaining safe area restrictions within the game view.</returns>
    private PixelInsets2 GetViewInsets(View view, int left, int top, int right, int bottom)
    {
        View root = view.RootView ?? view;

        root.GetLocationInWindow(_rootPosition);
        view.GetLocationInWindow(_viewPosition);

        int x = _viewPosition[0] - _rootPosition[0];
        int y = _viewPosition[1] - _rootPosition[1];

        return new PixelInsets2(
            Math.Clamp(left - x, 0, view.Width),
            Math.Clamp(top - y, 0, view.Height),
            Math.Clamp(right - (root.Width - x - view.Width), 0, view.Width),
            Math.Clamp(bottom - (root.Height - y - view.Height), 0, view.Height));
    }
}

using System;
using System.Runtime.InteropServices;

namespace Sachssoft.Engine.Platform.MacOs;

/// <summary>Provides native SDL and Cocoa window interoperability.</summary>
internal static class MacOsWindowNative
{
    /// <summary>Defines the native SDL2 library name.</summary>
    private const string SdlLibrary = "libSDL2-2.0.0.dylib";

    /// <summary>Defines the Objective-C runtime library path.</summary>
    private const string ObjectiveCLibrary = "/usr/lib/libobjc.A.dylib";

    /// <summary>Identifies the SDL Cocoa window subsystem.</summary>
    private const int CocoaSubsystem = 4;

    /// <summary>Represents native SDL window manager information.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 72)]
    private struct WindowInfo
    {
        /// <summary>Stores the SDL major version.</summary>
        [FieldOffset(0)] public byte Major;
        /// <summary>Stores the SDL minor version.</summary>
        [FieldOffset(1)] public byte Minor;
        /// <summary>Stores the SDL patch version.</summary>
        [FieldOffset(2)] public byte Patch;
        /// <summary>Identifies the native window subsystem.</summary>
        [FieldOffset(4)] public int Subsystem;
        /// <summary>Stores the native Cocoa window pointer.</summary>
        [FieldOffset(8)] public nint Window;
    }

    /// <summary>Represents native Cocoa edge insets.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct EdgeInsets
    {
        /// <summary>Stores the top inset in Cocoa points.</summary>
        public double Top;
        /// <summary>Stores the left inset in Cocoa points.</summary>
        public double Left;
        /// <summary>Stores the bottom inset in Cocoa points.</summary>
        public double Bottom;
        /// <summary>Stores the right inset in Cocoa points.</summary>
        public double Right;
    }

    /// <summary>Retrieves native window manager information from SDL.</summary>
    /// <param name="window">The SDL window pointer.</param>
    /// <param name="info">The native window information structure.</param>
    /// <returns>A nonzero value on success.</returns>
    [DllImport(SdlLibrary, EntryPoint = "SDL_GetWindowWMInfo", CallingConvention = CallingConvention.Cdecl)]
    private static extern int GetWindowInfo(nint window, ref WindowInfo info);

    /// <summary>Registers an Objective-C selector.</summary>
    /// <param name="name">The selector name.</param>
    /// <returns>The native selector pointer.</returns>
    [DllImport(ObjectiveCLibrary, EntryPoint = "sel_registerName")]
    private static extern nint RegisterSelector([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    /// <summary>Sends an Objective-C message returning a native pointer.</summary>
    /// <param name="receiver">The Objective-C receiver.</param>
    /// <param name="selector">The Objective-C selector.</param>
    /// <returns>The returned native pointer.</returns>
    [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
    private static extern nint SendPointer(nint receiver, nint selector);

    /// <summary>Retrieves Cocoa edge insets using the ARM64 return convention.</summary>
    /// <param name="receiver">The Objective-C receiver.</param>
    /// <param name="selector">The Objective-C selector.</param>
    /// <returns>The returned edge insets.</returns>
    [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
    private static extern EdgeInsets SendInsets(nint receiver, nint selector);

    /// <summary>Retrieves Cocoa edge insets using the Intel structure return convention.</summary>
    /// <param name="result">The returned edge insets.</param>
    /// <param name="receiver">The Objective-C receiver.</param>
    /// <param name="selector">The Objective-C selector.</param>
    [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend_stret")]
    private static extern void SendInsetsIntel(out EdgeInsets result, nint receiver, nint selector);

    /// <summary>Determines whether the current thread is the native main thread.</summary>
    /// <returns>A nonzero value on the main thread.</returns>
    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "pthread_main_np")]
    private static extern int IsMainThread();

    /// <summary>Stores the Cocoa content view selector.</summary>
    private static nint _contentViewSelector;

    /// <summary>Stores the Cocoa safe area selector.</summary>
    private static nint _safeAreaInsetsSelector;

    /// <summary>Attempts to retrieve the safe area of an SDL window's Cocoa content view.</summary>
    /// <param name="handle">The SDL window handle.</param>
    /// <param name="insets">The safe area distances in native view points.</param>
    /// <returns>True when the native safe area is available.</returns>
    internal static bool TryGetSafeArea(nint handle, out EdgeInsets insets)
    {
        insets = default;

        if (handle == 0 || IsMainThread() == 0)
            return false;

        if (_contentViewSelector == 0)
            _contentViewSelector = RegisterSelector("contentView");

        if (_safeAreaInsetsSelector == 0)
            _safeAreaInsetsSelector = RegisterSelector("safeAreaInsets");

        if (_contentViewSelector == 0 || _safeAreaInsetsSelector == 0)
            return false;

        var info = new WindowInfo { Major = 2, Minor = 32, Patch = 10 };

        if (GetWindowInfo(handle, ref info) == 0 ||
            info.Subsystem != CocoaSubsystem || info.Window == 0)
            return false;

        nint view = SendPointer(info.Window, _contentViewSelector);

        if (view == 0)
            return false;

        switch (RuntimeInformation.ProcessArchitecture)
        {
            case Architecture.Arm64:
                insets = SendInsets(view, _safeAreaInsetsSelector);
                return true;

            case Architecture.X64:
                SendInsetsIntel(out insets, view, _safeAreaInsetsSelector);
                return true;

            default:
                return false;
        }
    }
}

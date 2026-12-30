using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Sachssoft.Engine.Platform.MacOs;

/// <summary>
/// Provides the preferred user interface languages configured on macOS.
/// </summary>
public sealed class MacOsSystemLanguageService : ISystemLanguageService
{
    /// <summary>Defines the native Core Foundation framework path.</summary>
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    /// <summary>Identifies the Core Foundation UTF-8 string encoding.</summary>
    private const uint Utf8Encoding = 0x08000100;

    /// <summary>Retrieves the preferred system languages.</summary>
    [DllImport(CoreFoundation)]
    private static extern IntPtr CFLocaleCopyPreferredLanguages();

    /// <summary>Gets the number of elements in a native array.</summary>
    [DllImport(CoreFoundation)]
    private static extern nint CFArrayGetCount(IntPtr array);

    /// <summary>Gets an element from a native array.</summary>
    [DllImport(CoreFoundation)]
    private static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, nint index);

    /// <summary>Gets the length of a native string.</summary>
    [DllImport(CoreFoundation)]
    private static extern nint CFStringGetLength(IntPtr value);

    /// <summary>Gets the maximum encoded size of a native string.</summary>
    [DllImport(CoreFoundation)]
    private static extern nint CFStringGetMaximumSizeForEncoding(nint length, uint encoding);

    /// <summary>Copies a native string into an encoded buffer.</summary>
    [DllImport(CoreFoundation)]
    private static extern byte CFStringGetCString(IntPtr value, IntPtr buffer, nint size, uint encoding);

    /// <summary>Releases an owned Core Foundation object.</summary>
    [DllImport(CoreFoundation)]
    private static extern void CFRelease(IntPtr value);

    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        if (!OperatingSystem.IsMacOS())
            return new DefaultSystemLanguageService().GetPreferredCultures();

        IntPtr array = CFLocaleCopyPreferredLanguages();

        if (array == IntPtr.Zero)
            return new DefaultSystemLanguageService().GetPreferredCultures();

        try
        {
            var cultures = new List<CultureInfo>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            nint count = CFArrayGetCount(array);

            for (nint i = 0; i < count; i++)
            {
                string? name = ReadString(CFArrayGetValueAtIndex(array, i));

                if (string.IsNullOrWhiteSpace(name) || name == "und")
                    continue;

                try
                {
                    CultureInfo culture = CultureInfo.GetCultureInfo(name);

                    if (culture.Name.Length > 0 && names.Add(culture.Name))
                        cultures.Add(culture);
                }
                catch (CultureNotFoundException)
                {
                    // Ignore unsupported cultures.
                }
            }

            return cultures.Count > 0
                ? cultures.AsReadOnly()
                : new DefaultSystemLanguageService().GetPreferredCultures();
        }
        finally
        {
            CFRelease(array);
        }
    }

    /// <summary>Converts a native Core Foundation string to a managed string.</summary>
    private static string? ReadString(IntPtr value)
    {
        if (value == IntPtr.Zero)
            return null;

        nint size = CFStringGetMaximumSizeForEncoding(CFStringGetLength(value), Utf8Encoding) + 1;

        if (size <= 0)
            return null;

        IntPtr buffer = Marshal.AllocHGlobal(size);

        try
        {
            return CFStringGetCString(value, buffer, size, Utf8Encoding) != 0
                ? Marshal.PtrToStringUTF8(buffer)
                : null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}

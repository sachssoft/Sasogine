using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Sachssoft.Engine.Platform.Windows;

/// <summary>
/// Provides the preferred user interface languages configured on Windows.
/// </summary>
public sealed class WindowsSystemLanguageService : ISystemLanguageService
{
    /// <summary>Requests language names instead of numeric language identifiers.</summary>
    private const uint MuiLanguageName = 0x8;

    /// <summary>Retrieves the preferred Windows user interface languages.</summary>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetUserPreferredUILanguages(
        uint flags, out uint count, IntPtr buffer, ref uint length);

    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        if (!OperatingSystem.IsWindows())
            return new DefaultSystemLanguageService().GetPreferredCultures();

        uint length = 0;

        if (GetUserPreferredUILanguages(MuiLanguageName, out _, IntPtr.Zero, ref length) == 0 || length < 2)
            return new DefaultSystemLanguageService().GetPreferredCultures();

        IntPtr buffer = Marshal.AllocHGlobal(checked((int)length * sizeof(char)));

        try
        {
            if (GetUserPreferredUILanguages(MuiLanguageName, out _, buffer, ref length) == 0)
                return new DefaultSystemLanguageService().GetPreferredCultures();

            var cultures = new List<CultureInfo>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string value = Marshal.PtrToStringUni(buffer, checked((int)length)) ?? string.Empty;

            foreach (string name in value.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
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
            Marshal.FreeHGlobal(buffer);
        }
    }
}

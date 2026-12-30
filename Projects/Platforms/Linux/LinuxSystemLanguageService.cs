using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Platform.Linux;

/// <summary>
/// Provides the preferred user interface languages configured on Linux.
/// </summary>
public sealed class LinuxSystemLanguageService : ISystemLanguageService
{
    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        if (!OperatingSystem.IsLinux())
            return new DefaultSystemLanguageService().GetPreferredCultures();

        var cultures = new List<CultureInfo>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? locale = Environment.GetEnvironmentVariable("LC_ALL");

        if (string.IsNullOrWhiteSpace(locale))
            locale = Environment.GetEnvironmentVariable("LC_MESSAGES");

        if (string.IsNullOrWhiteSpace(locale))
            locale = Environment.GetEnvironmentVariable("LANG");

        string? primary = locale?.Split('.')[0].Split('@')[0];

        if (primary is "C" or "POSIX")
            return Array.Empty<CultureInfo>();

        string? preferred = Environment.GetEnvironmentVariable("LANGUAGE");

        if (!string.IsNullOrWhiteSpace(preferred))
        {
            foreach (string name in preferred.Split(':', StringSplitOptions.RemoveEmptyEntries))
                AddCulture(name, cultures, names);
        }

        AddCulture(locale, cultures, names);

        return cultures.Count > 0
            ? cultures.AsReadOnly()
            : new DefaultSystemLanguageService().GetPreferredCultures();
    }

    /// <summary>Adds a valid normalized locale while preserving preference order.</summary>
    private static void AddCulture(string? name, List<CultureInfo> cultures, HashSet<string> names)
    {
        if (string.IsNullOrWhiteSpace(name))
            return;

        name = name.Trim().Split('.')[0].Split('@')[0].Replace('_', '-');

        if (name is "C" or "POSIX" or "und")
            return;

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
}

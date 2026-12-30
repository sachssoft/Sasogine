using Android.OS;
using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Platform.Android;

/// <summary>
/// Provides the preferred user interface languages configured on Android.
/// </summary>
public sealed class AndroidSystemLanguageService : ISystemLanguageService
{
    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(24))
            return new DefaultSystemLanguageService().GetPreferredCultures();

        var locales = global::Android.Content.Res.Resources.System?.Configuration?.Locales;

        if (locales is null)
            return new DefaultSystemLanguageService().GetPreferredCultures();

        var cultures = new List<CultureInfo>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < locales.Size(); i++)
        {
            string? name = locales.Get(i)?.ToLanguageTag();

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
                // Ignore locales unsupported by the runtime.
            }
        }

        return cultures.Count > 0
            ? cultures.AsReadOnly()
            : new DefaultSystemLanguageService().GetPreferredCultures();
    }
}

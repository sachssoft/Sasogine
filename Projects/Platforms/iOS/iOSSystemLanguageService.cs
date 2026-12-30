using Foundation;
using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Platform.iOS;

/// <summary>
/// Provides the preferred user interface languages configured on iOS.
/// </summary>
public sealed class iOSSystemLanguageService : ISystemLanguageService
{
    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        var cultures = new List<CultureInfo>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string name in NSLocale.PreferredLanguages)
        {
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

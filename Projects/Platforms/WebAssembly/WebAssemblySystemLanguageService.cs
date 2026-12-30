using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Sachssoft.Engine.Platform.WebAssembly;

/// <summary>
/// Provides the preferred user interface languages configured in the browser.
/// </summary>
[SupportedOSPlatform("browser")]
public sealed partial class WebAssemblySystemLanguageService : ISystemLanguageService
{
    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        var cultures = new List<CultureInfo>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string name in GetBrowserLanguages())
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
                // Ignore unsupported browser languages.
            }
        }

        return cultures.Count > 0
            ? cultures.AsReadOnly()
            : new DefaultSystemLanguageService().GetPreferredCultures();
    }

    /// <summary>
    /// Retrieves the preferred browser languages in priority order.
    /// </summary>
    /// <returns>The preferred browser language tags.</returns>
    [JSImport("globalThis.navigator.languages.slice")]
    [return: JSMarshalAs<JSType.Array<JSType.String>>]
    private static partial string[] GetBrowserLanguages();
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Services.Platform;

/// <summary>
/// Provides the default user interface language reported by the .NET runtime.
/// </summary>
/// <remarks>
/// Platforms that expose multiple preferred languages can provide their own
/// implementation of <see cref="ISystemLanguageService"/>.
/// </remarks>
public sealed class DefaultSystemLanguageService : ISystemLanguageService
{
    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures()
    {
        CultureInfo culture = CultureInfo.CurrentUICulture;

        if (culture.Name.Length == 0)
            return Array.Empty<CultureInfo>();

        return new[] { culture };
    }
}

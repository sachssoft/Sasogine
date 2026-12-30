using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Services.Platform;

/// <summary>
/// Provides the preferred user interface languages of the current platform.
/// </summary>
public interface ISystemLanguageService
{
    /// <summary>
    /// Gets the preferred user interface cultures in descending order of preference.
    /// </summary>
    /// <returns>
    /// The preferred cultures, or an empty collection if no language information
    /// is available.
    /// </returns>
    IReadOnlyList<CultureInfo> GetPreferredCultures();
}

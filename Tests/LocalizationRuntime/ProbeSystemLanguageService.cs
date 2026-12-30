using Sachssoft.Engine.Services.Platform;
using System.Globalization;

namespace LocalizationRuntime;

/// <summary>
/// Provides deterministic preferred cultures for service integration tests.
/// </summary>
internal sealed class ProbeSystemLanguageService : ISystemLanguageService
{
    /// <inheritdoc/>
    public IReadOnlyList<CultureInfo> GetPreferredCultures() =>
        new[] { CultureInfo.GetCultureInfo("ru-RU"), CultureInfo.GetCultureInfo("de-DE") };
}

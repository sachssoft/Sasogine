using Sachssoft.Engine;

namespace LocalizationRuntime;

/// <summary>
/// Provides an application owner for localization and service integration tests.
/// </summary>
internal sealed class ProbeApplication : GameApplicationBase
{
    /// <summary>
    /// Initializes a new application with optional service configuration.
    /// </summary>
    /// <param name="configuration">The optional application configuration.</param>
    public ProbeApplication(GameConfiguration? configuration = null)
        : base(configuration)
    {
    }
}

using Sachssoft.Engine.Properties;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Provides independently configurable permission flags without a scene or graphics device.</summary>
internal sealed class TestProvider : ICustomPropertyProvider
{
    /// <inheritdoc/>
    public bool AreCustomPropertiesEnabled
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public bool IsScriptingEnabled
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public CustomPropertyCollection? CustomProperties
    {
        get;
        private set;
    }

    /// <inheritdoc/>
    public CustomPropertyCollection GetOrCreateCustomProperties() => CustomProperties ??= new CustomPropertyCollection();
}

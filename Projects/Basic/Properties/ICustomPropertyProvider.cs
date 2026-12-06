namespace Sachssoft.Engine.Properties;

/// <summary>
/// Provides opt-in custom property storage and script access policy independently of any scripting engine.
/// </summary>
public interface ICustomPropertyProvider
{
    /// <summary>Gets or sets whether custom properties are active.</summary>
    bool AreCustomPropertiesEnabled { get; set; }

    /// <summary>Gets or sets whether scripting is permitted for this provider.</summary>
    bool IsScriptingEnabled { get; set; }

    /// <summary>Gets existing property storage, or null if no storage has been allocated.</summary>
    CustomPropertyCollection? CustomProperties { get; }

    /// <summary>Obtains property storage, creating an empty collection only when needed.</summary>
    /// <returns>The property collection, without changing either enable flag.</returns>
    CustomPropertyCollection GetOrCreateCustomProperties();
}


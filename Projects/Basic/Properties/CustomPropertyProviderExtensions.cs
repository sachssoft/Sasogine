using System;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Provides guarded property access for scripting adapters without exposing the underlying collection.
/// </summary>
public static class CustomPropertyProviderExtensions
{
    /// <summary>Attempts to read a script-visible property value.</summary>
    /// <param name="provider">Object exposing custom properties.</param>
    /// <param name="name">Property name.</param>
    /// <param name="value">An independent copy of the value on success; otherwise null.</param>
    /// <returns>True only when all enable flags and read permissions allow access.</returns>
    public static bool TryReadScriptProperty(this ICustomPropertyProvider provider, string name, [NotNullWhen(true)] out object? value)
    {
        value = null;

        if (!TryGetScriptProperty(provider, name, CustomPropertyAccess.Read, out var property))
            return false;

        value = property.Value;
        return true;
    }

    /// <summary>Attempts to assign a validated script-writable property value.</summary>
    /// <param name="provider">Object exposing custom properties.</param>
    /// <param name="name">Property name.</param>
    /// <param name="value">Candidate value.</param>
    /// <returns>True only when access and type validation succeed.</returns>
    public static bool TryWriteScriptProperty(this ICustomPropertyProvider provider, string name, object value)
    {
        if (!TryGetScriptProperty(provider, name, CustomPropertyAccess.Write, out var property) ||
            !property.Definition.Type.CanStore(value))
            return false;

        property.Value = value;
        return true;
    }

    /// <summary>Resolves an enabled property subject to the provider and property permission gates.</summary>
    /// <param name="provider">Object exposing custom properties.</param>
    /// <param name="name">Property name.</param>
    /// <param name="access">Required permission.</param>
    /// <param name="property">The permitted property on success; otherwise null.</param>
    /// <returns>Whether access is permitted.</returns>
    private static bool TryGetScriptProperty(ICustomPropertyProvider provider, string name,
        CustomPropertyAccess access, [NotNullWhen(true)] out CustomProperty? property)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        property = null;

        var properties = provider.CustomProperties;

        if (!provider.AreCustomPropertiesEnabled || !provider.IsScriptingEnabled ||
            properties == null || !properties.TryGet(name, out var candidate) ||
            !candidate.IsEnabled || (candidate.ScriptAccess & access) != access)
            return false;

        property = candidate;
        return true;
    }
}


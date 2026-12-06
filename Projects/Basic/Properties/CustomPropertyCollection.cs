using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Manages uniquely named custom properties for a single definition or runtime object.
/// </summary>
public sealed class CustomPropertyCollection : IReadOnlyCollection<CustomProperty>
{
    /// <summary>Stores properties by their case-sensitive names.</summary>
    private readonly Dictionary<string, CustomProperty> _properties = new(StringComparer.Ordinal);

    /// <summary>Gets the number of registered properties.</summary>
    public int Count => _properties.Count;

    /// <summary>Gets the existing property with the specified name.</summary>
    /// <param name="name">Property name.</param>
    public CustomProperty this[string name] => _properties[name];

    /// <summary>Adds an independent property initialized from a definition.</summary>
    /// <param name="definition">Definition to instantiate.</param>
    /// <returns>The newly added property.</returns>
    /// <exception cref="ArgumentException">The name is already in use.</exception>
    public CustomProperty Add(CustomPropertyDefinition definition)
    {
        var property = new CustomProperty(definition);
        _properties.Add(property.Name, property);
        return property;
    }

    /// <summary>Attempts to find a property without creating one.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="property">The property when found; otherwise null.</param>
    /// <returns>True if a property with that name exists.</returns>
    public bool TryGet(string name, [NotNullWhen(true)] out CustomProperty? property) => _properties.TryGetValue(name, out property);

    /// <summary>Removes the property with the specified name.</summary>
    /// <param name="name">Property name.</param>
    /// <returns>True if the property existed and was removed.</returns>
    public bool Remove(string name) => _properties.Remove(name);

    /// <summary>Removes all custom properties.</summary>
    public void Clear() => _properties.Clear();

    /// <summary>Enumerates properties opted into persistence, including disabled properties.</summary>
    /// <returns>The properties to serialize using the application's chosen format.</returns>
    public IEnumerable<CustomProperty> GetSerializableProperties()
    {
        foreach (var property in _properties.Values)
        {
            if (property.IsSerializable)
                yield return property;
        }
    }

    /// <summary>Creates an independent collection containing copies of all properties.</summary>
    /// <returns>The copied collection.</returns>
    public CustomPropertyCollection Clone()
    {
        var result = new CustomPropertyCollection();

        foreach (var property in _properties.Values)
            result._properties.Add(property.Name, property.Clone());

        return result;
    }

    /// <summary>Enumerates the properties held by this collection.</summary>
    /// <returns>An enumerator over the current properties.</returns>
    public IEnumerator<CustomProperty> GetEnumerator() => _properties.Values.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}


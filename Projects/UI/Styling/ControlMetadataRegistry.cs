using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Stores compiler-generated control metadata on demand for development tools.</summary>
public sealed class ControlMetadataRegistry
{
    /// <summary>Stores exact-type registrations without duplicating inherited entries.</summary>
    private readonly Dictionary<Type, ControlMetadata> _entries = new();

    /// <summary>Gets the registered control metadata entries.</summary>
    public IEnumerable<ControlMetadata> Entries => _entries.Values;

    /// <summary>Registers one entry for a control type.</summary>
    /// <param name="metadata">The generated or explicitly authored metadata.</param>
    public void Register(ControlMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        _entries.Add(metadata.ControlType, metadata);
    }

    /// <summary>Finds metadata for an exact control type.</summary>
    /// <param name="controlType">The requested control type.</param>
    /// <returns>The registered metadata, or null when absent.</returns>
    public ControlMetadata? Find(Type controlType) => _entries.TryGetValue(controlType, out var metadata) ? metadata : null;

    /// <summary>Enumerates style properties from the most derived type through its registered bases.</summary>
    /// <param name="controlType">The requested control type.</param>
    /// <returns>Each distinct style key, with the most derived definition taking precedence.</returns>
    public IEnumerable<ControlPropertyMetadata> GetProperties(Type controlType)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<Type>();
        for (ControlMetadata? entry = Find(controlType); entry is not null && visited.Add(entry.ControlType);
             entry = entry.BaseType is null ? null : Find(entry.BaseType))
        {
            foreach (var property in entry.Properties)
                if (names.Add(property.Name))
                    yield return property;
        }
    }
}

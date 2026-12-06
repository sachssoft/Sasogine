using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Registers stable custom property type identifiers for application-owned serialization and editing.
/// </summary>
public sealed class CustomPropertyRegistry
{
    /// <summary>Stores descriptors using their stable identifiers.</summary>
    private readonly Dictionary<string, CustomPropertyType> _types = new(StringComparer.Ordinal);

    /// <summary>Creates a registry with optional built-in scalar, geometry and reference types.</summary>
    /// <param name="includeBuiltInTypes">Whether to register the standard types.</param>
    public CustomPropertyRegistry(bool includeBuiltInTypes = true)
    {
        if (!includeBuiltInTypes)
            return;

        Register(CustomPropertyType.Create<bool>("Boolean"));
        Register(CustomPropertyType.Create<int>("Integer"));
        Register(CustomPropertyType.Create<long>("Int64"));
        Register(CustomPropertyType.Create<float>("Float", validate: float.IsFinite));
        Register(CustomPropertyType.Create<double>("Double", validate: double.IsFinite));
        Register(CustomPropertyType.Create<string>("String"));
        Register(CustomPropertyType.Create<Point2>("Point2"));
        Register(CustomPropertyType.Create<Point3>("Point3"));
        Register(CustomPropertyType.Create<Vector2>("Vector2"));
        Register(CustomPropertyType.Create<Vector3>("Vector3"));
        Register(CustomPropertyType.Create<Size2>("Size2"));
        Register(CustomPropertyType.Create<Size3>("Size3"));
        Register(CustomPropertyType.Create<Color>("Color"));
        Register(CustomPropertyType.Create<string>("ObjectReference"));
        Register(CustomPropertyType.Create<string>("AssetReference"));
        Register(CustomPropertyType.Create<string>("ScriptReference"));
        Register(CustomPropertyType.CreateArray<int>("IntegerArray", Get("Integer")));
        Register(CustomPropertyType.CreateArray<float>("FloatArray", Get("Float")));
        Register(CustomPropertyType.CreateArray<string>("StringArray", Get("String")));
        Register(CustomPropertyType.CreateList<int>("IntegerList", Get("Integer")));
        Register(CustomPropertyType.CreateList<float>("FloatList", Get("Float")));
        Register(CustomPropertyType.CreateList<string>("StringList", Get("String")));
    }

    /// <summary>Gets the registered descriptors without allowing registration changes.</summary>
    public IEnumerable<CustomPropertyType> Types => _types.Values;

    /// <summary>Adds a type descriptor with a unique, case-sensitive identifier.</summary>
    /// <param name="type">Descriptor to register.</param>
    /// <exception cref="ArgumentNullException">The descriptor is null.</exception>
    /// <exception cref="ArgumentException">The identifier is already registered.</exception>
    public void Register(CustomPropertyType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _types.Add(type.Id, type);
    }

    /// <summary>Finds a descriptor by its registered identifier.</summary>
    /// <param name="id">Stable identifier.</param>
    /// <returns>The registered descriptor.</returns>
    /// <exception cref="KeyNotFoundException">The identifier is not registered.</exception>
    public CustomPropertyType Get(string id) => _types[id];

    /// <summary>Attempts to find a descriptor by its registered identifier.</summary>
    /// <param name="id">Stable identifier.</param>
    /// <param name="type">The descriptor when found; otherwise null.</param>
    /// <returns>True if a descriptor was found.</returns>
    public bool TryGet(string id, [NotNullWhen(true)] out CustomPropertyType? type) => _types.TryGetValue(id, out type);
}


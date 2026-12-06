using System;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Describes a named property, initial value and default access configuration.
/// </summary>
public sealed class CustomPropertyDefinition : IDefinition
{
    /// <summary>Independent storage for the initial value.</summary>
    private readonly object _defaultValue;

    /// <summary>Creates a property definition with optional script and persistence settings.</summary>
    /// <param name="name">Non-empty, case-sensitive property name.</param>
    /// <param name="type">Registered value descriptor.</param>
    /// <param name="defaultValue">Initial value matching the descriptor.</param>
    /// <param name="isEnabled">Initial enabled state.</param>
    /// <param name="isSerializable">Whether the property is included in persistence enumeration.</param>
    /// <param name="scriptAccess">Initial script permissions, denied by default.</param>
    /// <exception cref="ArgumentException">The name or value is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The permissions contain undefined flags.</exception>
    /// <exception cref="ArgumentNullException">The type descriptor is null.</exception>
    public CustomPropertyDefinition(string name, CustomPropertyType type, object defaultValue, bool isEnabled = true,
        bool isSerializable = true, CustomPropertyAccess scriptAccess = CustomPropertyAccess.None)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(type);

        if ((scriptAccess & ~CustomPropertyAccess.ReadWrite) != 0)
            throw new ArgumentOutOfRangeException(nameof(scriptAccess));

        Name = name;
        Type = type;
        _defaultValue = type.CopyValue(defaultValue);
        IsEnabled = isEnabled;
        IsSerializable = isSerializable;
        ScriptAccess = scriptAccess;
    }

    /// <summary>Gets the unique name within a property collection.</summary>
    public string Name { get; }

    /// <summary>Gets the registered type descriptor.</summary>
    public CustomPropertyType Type { get; }

    /// <summary>Gets an independent copy of the initial value.</summary>
    public object DefaultValue => Type.CopyValue(_defaultValue);

    /// <summary>Gets whether new instances are enabled.</summary>
    public bool IsEnabled { get; }

    /// <summary>Gets whether new instances are included in persistence.</summary>
    public bool IsSerializable { get; }

    /// <summary>Gets the initial script permissions.</summary>
    public CustomPropertyAccess ScriptAccess { get; }
}


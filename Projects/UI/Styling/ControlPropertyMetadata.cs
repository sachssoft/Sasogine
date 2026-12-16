using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Describes a registered style property without inspecting a control instance.</summary>
public sealed class ControlPropertyMetadata
{
    /// <summary>Creates metadata for a named style property.</summary>

    /// <param name="name">The property and persisted style key.</param>

    /// <param name="valueType">The exact property value type.</param>

    /// <param name="converter">The registered style converter identifier, when known.</param>
    public ControlPropertyMetadata(string name, Type valueType, string? converter)
    {
        Name = name;
        ValueType = valueType;
        Converter = converter;
        DisplayName = name;
    }


    /// <summary>Gets the stable style key.</summary>
    public string Name
    {
        get;
    }

    /// <summary>Gets the exact value type, including nullable value types.</summary>
    public Type ValueType
    {
        get;
    }

    /// <summary>Gets the registered converter identifier, if known.</summary>
    public string? Converter
    {
        get;
    }

    /// <summary>Gets the English display label.</summary>
    public string DisplayName
    {
        get;
        init;
    }

    /// <summary>Gets the English tooltip text.</summary>
    public string Description
    {
        get;
        init;
    } = string.Empty;

    /// <summary>Gets the English property group.</summary>
    public string Category
    {
        get;
        init;
    } = "General";

    /// <summary>Gets the optional sort order.</summary>
    public int? Order
    {
        get;
        init;
    }

    /// <summary>Gets the optional suggested minimum.</summary>
    public double? Min
    {
        get;
        init;
    }

    /// <summary>Gets the optional suggested maximum.</summary>
    public double? Max
    {
        get;
        init;
    }

    /// <summary>Gets the optional editing increment.</summary>
    public double? Step
    {
        get;
        init;
    }

    /// <summary>Gets the optional display precision.</summary>
    public int? Precision
    {
        get;
        init;
    }

    /// <summary>Gets the optional unit label.</summary>
    public string? Unit
    {
        get;
        init;
    }

    /// <summary>Gets the optional display format.</summary>
    public string? Format
    {
        get;
        init;
    }

    /// <summary>Gets the optional preferred editor identifier.</summary>
    public string? Editor
    {
        get;
        init;
    }

    /// <summary>Gets whether the declared class fallback is known.</summary>
    public bool HasDefaultValue
    {
        get;
        init;
    }

    /// <summary>Gets the class fallback, not an inherited style value.</summary>
    public object? DefaultValue
    {
        get;
        init;
    }

    /// <summary>Gets whether the inspector displays this property.</summary>
    public bool IsVisible
    {
        get;
        init;
    } = true;

    /// <summary>Gets whether the editor disallows changes.</summary>
    public bool IsReadOnly
    {
        get;
        init;
    }

    /// <summary>Gets whether this property is advanced.</summary>
    public bool IsAdvanced
    {
        get;
        init;
    }

    /// <summary>Gets whether null is accepted by the editor.</summary>
    public bool IsNullable
    {
        get;
        init;
    }

    /// <summary>Gets the generated enumeration member names, when applicable.</summary>
    public IReadOnlyList<string> EnumNames
    {
        get;
        init;
    } = Array.Empty<string>();
}

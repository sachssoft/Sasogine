using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Describes one control type and its directly declared style properties.</summary>
public sealed class ControlMetadata
{
    /// <summary>Creates one control metadata entry.</summary>

    /// <param name="controlType">The declared control type.</param>

    /// <param name="baseType">The immediate control base type, or null.</param>

    /// <param name="properties">The directly declared properties, excluding inherited entries.</param>

    /// <param name="factory">An optional parameterless factory for concrete controls.</param>
    public ControlMetadata(Type controlType, Type? baseType, IReadOnlyList<ControlPropertyMetadata> properties, Func<Control>? factory = null)
    {
        ControlType = controlType;
        BaseType = baseType;
        Properties = properties;
        Factory = factory;
    }


    /// <summary>Gets the control type.</summary>
    public Type ControlType
    {
        get;
    }

    /// <summary>Gets the immediate base control type.</summary>
    public Type? BaseType
    {
        get;
    }

    /// <summary>Gets only the directly declared style properties.</summary>
    public IReadOnlyList<ControlPropertyMetadata> Properties
    {
        get;
    }

    /// <summary>Gets an optional factory; abstract or non-default-constructible controls have none.</summary>
    public Func<Control>? Factory
    {
        get;
    }
}

using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Describes a registered custom property value type without runtime member discovery.
/// </summary>
/// <remarks>
/// Values are non-null. Mutable values require a copy function that returns independent
/// data; immutable value types and strings can be copied directly.
/// </remarks>
public sealed class CustomPropertyType
{
    /// <summary>Copies a validated property value.</summary>
    private readonly Func<object, object> _copy;

    /// <summary>Checks the value type and optional application constraints.</summary>
    private readonly Func<object?, bool> _validate;

    /// <summary>Initializes a type descriptor with explicit value operations.</summary>
    /// <param name="id">Stable identifier used by serializers and editors.</param>
    /// <param name="valueType">Managed value type.</param>
    /// <param name="copy">Independent copy operation.</param>
    /// <param name="validate">Value validation operation.</param>
    private CustomPropertyType(string id, Type valueType, Func<object, object> copy, Func<object?, bool> validate)
    {
        Id = id;
        ValueType = valueType;
        _copy = copy;
        _validate = validate;
    }

    /// <summary>Gets the stable, case-sensitive identifier of the property type.</summary>
    public string Id { get; }

    /// <summary>Gets the managed value type.</summary>
    public Type ValueType { get; }

    /// <summary>Creates a descriptor for an explicitly supported managed value type.</summary>
    /// <typeparam name="T">The non-null value type.</typeparam>
    /// <param name="id">Stable identifier independent of the managed type name.</param>
    /// <param name="copy">Independent copy function for mutable values, including structs containing mutable references.</param>
    /// <param name="validate">Optional validation function.</param>
    /// <returns>The new descriptor.</returns>
    /// <exception cref="ArgumentException">The identifier is empty or a reference type requires a copy function.</exception>
    public static CustomPropertyType Create<T>(string id, Func<T, T>? copy = null, Func<T, bool>? validate = null)
        where T : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        if (!typeof(T).IsValueType && typeof(T) != typeof(string) && copy == null)
            throw new ArgumentException("Reference values require an explicit copy function.", nameof(copy));

        return new CustomPropertyType(id, typeof(T),
            value => copy == null ? value : copy((T)value),
            value => value is T typed && (validate == null || validate(typed)));
    }

    /// <summary>Creates a descriptor for arrays with independently copied elements.</summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="id">Stable identifier for the array type.</param>
    /// <param name="elementType">Registered descriptor for individual elements.</param>
    /// <returns>The array descriptor.</returns>
    public static CustomPropertyType CreateArray<T>(string id, CustomPropertyType elementType)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(elementType);

        if (elementType.ValueType != typeof(T))
            throw new ArgumentException("The element descriptor must match the element type.", nameof(elementType));

        return Create<T[]>(id, values =>
        {
            var result = new T[values.Length];

            for (int i = 0; i < values.Length; i++)
                result[i] = (T)elementType.CopyValue(values[i]);

            return result;
        }, values =>
        {
            foreach (var value in values)
            {
                if (!elementType.CanStore(value))
                    return false;
            }

            return true;
        });
    }

    /// <summary>Creates a descriptor for lists with independently copied elements.</summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="id">Stable identifier for the list type.</param>
    /// <param name="elementType">Registered descriptor for individual elements.</param>
    /// <returns>The list descriptor.</returns>
    public static CustomPropertyType CreateList<T>(string id, CustomPropertyType elementType)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(elementType);

        if (elementType.ValueType != typeof(T))
            throw new ArgumentException("The element descriptor must match the element type.", nameof(elementType));

        return Create<List<T>>(id, values =>
        {
            var result = new List<T>(values.Count);

            foreach (var value in values)
                result.Add((T)elementType.CopyValue(value));

            return result;
        }, values =>
        {
            foreach (var value in values)
            {
                if (!elementType.CanStore(value))
                    return false;
            }

            return true;
        });
    }

    /// <summary>Determines whether a value has the correct type and satisfies the registered constraints.</summary>
    /// <param name="value">Candidate value.</param>
    /// <returns>True if the value is valid.</returns>
    public bool CanStore(object? value) => _validate(value);

    /// <summary>Validates and copies a value for independent storage or retrieval.</summary>
    /// <param name="value">Value to copy.</param>
    /// <returns>The copied value.</returns>
    /// <exception cref="ArgumentException">The supplied value does not match the descriptor.</exception>
    /// <exception cref="InvalidOperationException">The registered copy operation returned an invalid value.</exception>
    public object CopyValue(object value)
    {
        if (!CanStore(value))
            throw new ArgumentException($"Value must match custom property type '{Id}'.", nameof(value));

        object result = _copy(value);

        if (!CanStore(result))
            throw new InvalidOperationException($"Copy operation for '{Id}' returned an invalid value.");

        return result;
    }
}


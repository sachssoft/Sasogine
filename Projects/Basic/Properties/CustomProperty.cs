using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Stores an independent custom property value and its editable access settings.
/// </summary>
public sealed class CustomProperty : INotifyPropertyChanged
{
    /// <summary>Indicates whether the property is available to scripts.</summary>
    private bool _isEnabled;

    /// <summary>Indicates whether the property is included in persistence.</summary>
    private bool _isSerializable;

    /// <summary>Stores the permissions granted to a script.</summary>
    private CustomPropertyAccess _scriptAccess;

    /// <summary>Stores the validated, independently owned property value.</summary>
    private object _value;

    /// <summary>Occurs when a value or access setting changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Creates an independent property from its definition.</summary>
    /// <param name="definition">Property definition.</param>
    /// <exception cref="ArgumentNullException">The definition is null.</exception>
    public CustomProperty(CustomPropertyDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Definition = definition;
        _value = definition.DefaultValue;
        _isEnabled = definition.IsEnabled;
        _isSerializable = definition.IsSerializable;
        _scriptAccess = definition.ScriptAccess;
    }

    /// <summary>Gets the immutable name, type and initial configuration.</summary>
    public CustomPropertyDefinition Definition { get; }

    /// <summary>Gets the unique property name.</summary>
    public string Name => Definition.Name;

    /// <summary>Gets or sets the value; mutable data is copied on both access and assignment.</summary>
    public object Value
    {
        get => Definition.Type.CopyValue(_value);
        set
        {
            object copy = Definition.Type.CopyValue(value);

            if (Equals(_value, copy))
                return;

            _value = copy;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }

    /// <summary>Gets or sets whether scripts can access this property when otherwise permitted.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
                return;

            _isEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
        }
    }

    /// <summary>Gets or sets whether the property is included in persistence enumeration.</summary>
    public bool IsSerializable
    {
        get => _isSerializable;
        set
        {
            if (_isSerializable == value)
                return;

            _isSerializable = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSerializable)));
        }
    }

    /// <summary>Gets or sets the permitted script operations.</summary>
    public CustomPropertyAccess ScriptAccess
    {
        get => _scriptAccess;
        set
        {
            if ((value & ~CustomPropertyAccess.ReadWrite) != 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_scriptAccess == value)
                return;

            _scriptAccess = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ScriptAccess)));
        }
    }

    /// <summary>Creates an independent copy of the current value and access settings.</summary>
    /// <returns>The copied property.</returns>
    public CustomProperty Clone()
    {
        return new CustomProperty(Definition)
        {
            Value = _value,
            IsEnabled = _isEnabled,
            IsSerializable = _isSerializable,
            ScriptAccess = _scriptAccess
        };
    }

    /// <summary>Restores the initial value without changing access settings.</summary>
    public void ResetValue()
    {
        Value = Definition.DefaultValue;
    }
}


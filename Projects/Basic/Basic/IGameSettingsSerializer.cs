using System.Collections.Generic;
using System.IO;

namespace Sachssoft.Engine;

/// <summary>Defines format-independent serialization of application settings.</summary>
/// <remarks>
/// Values are null, supported scalar values, dictionaries with string keys, or arrays of supported values.
/// Implementations must preserve supported value types and leave streams open.
/// </remarks>
public interface IGameSettingsSerializer
{
    /// <summary>Deserializes settings from a readable stream.</summary>
    /// <param name="stream">The stream containing persisted settings.</param>
    /// <returns>The deserialized setting values.</returns>
    /// <exception cref="InvalidDataException">The settings data is invalid.</exception>
    Dictionary<string, object?> Deserialize(Stream stream);

    /// <summary>Serializes settings to a writable stream.</summary>
    /// <param name="stream">The destination stream.</param>
    /// <param name="values">The settings to persist.</param>
    void Serialize(Stream stream, IReadOnlyDictionary<string, object?> values);
}

using Sachssoft.Documents;
using Sachssoft.Documents.Formats.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace Sachssoft.Engine.Documents.Serialization;

/// <summary>Serializes application settings through an explicitly selected Sasodoc formatter.</summary>
/// <remarks>
/// The default format is JSON. Stable scalar type identifiers preserve numeric types across round trips.
/// Nested dictionaries and object arrays are written as structured document values.
/// </remarks>
public sealed class SasodocGameSettingsSerializer : IGameSettingsSerializer
{
    /// <summary>Limits nested settings to a safe document depth.</summary>
    private const int MAX_DEPTH = 24;

    /// <summary>Stores the supported settings document format version.</summary>
    private const int VERSION = 1;

    /// <summary>Stores the formatter factory used for independent operations.</summary>
    private readonly Func<IDocumentFormatter> _createFormatter;

    /// <summary>Initializes a serializer using the Sasodoc JSON formatter.</summary>
    public SasodocGameSettingsSerializer() : this(() => new JsonDocumentFormatter())
    {
    }

    /// <summary>Initializes a serializer with the supplied Sasodoc formatter factory.</summary>
    /// <param name="createFormatter">A factory returning a fresh document formatter for each operation.</param>
    public SasodocGameSettingsSerializer(Func<IDocumentFormatter> createFormatter)
    {
        _createFormatter = createFormatter ?? throw new ArgumentNullException(nameof(createFormatter));
    }

    /// <inheritdoc/>
    public Dictionary<string, object?> Deserialize(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        try
        {
            IDocumentFormatter formatter = _createFormatter();
            formatter.LoadFrom(stream);

            if (formatter.Reader.ReadInt32("Version", -1) != VERSION)
                throw new InvalidDataException("Unsupported settings document version.");

            return ReadDictionary(formatter.Reader, 0);
        }
        catch (Exception error) when (error is JsonException or FormatException or OverflowException or ArgumentException or InvalidOperationException)
        {
            throw new InvalidDataException("Invalid settings document.", error);
        }
    }

    /// <inheritdoc/>
    public void Serialize(Stream stream, IReadOnlyDictionary<string, object?> values)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(values);
        IDocumentFormatter formatter = _createFormatter();
        formatter.Writer.WriteInt32("Version", VERSION);
        WriteDictionary(formatter.Writer, values, 0);
        formatter.SaveTo(stream);
    }

    /// <summary>Writes a settings dictionary using a structured entry for each key.</summary>
    /// <param name="writer">The destination document writer.</param>
    /// <param name="values">The dictionary to write.</param>
    /// <param name="depth">The current nesting depth.</param>
    private static void WriteDictionary(FormatWriterBase writer, IReadOnlyDictionary<string, object?> values, int depth)
    {
        ValidateDepth(depth);
        var entries = new FormatWriterBase[values.Count];
        int index = 0;

        foreach (var pair in values)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(pair.Key);
            FormatWriterBase entry = writer.CreateWriter();
            entry.WriteString("Key", pair.Key);
            WriteValue(entry, pair.Value, depth + 1);
            entries[index++] = entry;
        }

        writer.WriteInt32("Count", entries.Length);
        writer.WriteArray("Entries", entries);
    }

    /// <summary>Reads a settings dictionary and rejects duplicate or malformed keys.</summary>
    /// <param name="reader">The source document reader.</param>
    /// <param name="depth">The current nesting depth.</param>
    /// <returns>The reconstructed settings dictionary.</returns>
    private static Dictionary<string, object?> ReadDictionary(FormatReaderBase reader, int depth)
    {
        ValidateDepth(depth);
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (FormatReaderBase entry in ReadEntries(reader))
        {
            string key = ReadRequiredString(entry, "Key");

            if (string.IsNullOrWhiteSpace(key) || !values.TryAdd(key, ReadValue(entry, depth + 1)))
                throw new InvalidDataException("Invalid or duplicate settings key.");
        }

        return values;
    }

    /// <summary>Writes a supported scalar or structured setting value.</summary>
    /// <param name="writer">The destination value writer.</param>
    /// <param name="value">The value to persist.</param>
    /// <param name="depth">The current nesting depth.</param>
    private static void WriteValue(FormatWriterBase writer, object? value, int depth)
    {
        ValidateDepth(depth);

        if (value is null)
        {
            writer.WriteString("Type", "null");
            return;
        }

        if (value is IReadOnlyDictionary<string, object?> dictionary)
        {
            writer.WriteString("Type", "object");
            WriteDictionary(writer, dictionary, depth);
            return;
        }

        if (value is object?[] items)
        {
            writer.WriteString("Type", "array");
            var entries = new FormatWriterBase[items.Length];

            for (int i = 0; i < items.Length; i++)
            {
                entries[i] = writer.CreateWriter();
                WriteValue(entries[i], items[i], depth + 1);
            }

            writer.WriteInt32("Count", entries.Length);
            writer.WriteArray("Entries", entries);
            return;
        }

        (string type, string text) = value switch
        {
            string item => ("string", item),
            bool item => ("bool", item ? "true" : "false"),
            byte item => ("byte", item.ToString(CultureInfo.InvariantCulture)),
            sbyte item => ("sbyte", item.ToString(CultureInfo.InvariantCulture)),
            short item => ("int16", item.ToString(CultureInfo.InvariantCulture)),
            ushort item => ("uint16", item.ToString(CultureInfo.InvariantCulture)),
            int item => ("int32", item.ToString(CultureInfo.InvariantCulture)),
            uint item => ("uint32", item.ToString(CultureInfo.InvariantCulture)),
            long item => ("int64", item.ToString(CultureInfo.InvariantCulture)),
            ulong item => ("uint64", item.ToString(CultureInfo.InvariantCulture)),
            float item => ("single", item.ToString("R", CultureInfo.InvariantCulture)),
            double item => ("double", item.ToString("R", CultureInfo.InvariantCulture)),
            decimal item => ("decimal", item.ToString(CultureInfo.InvariantCulture)),
            char item => ("char", item.ToString()),
            Guid item => ("guid", item.ToString("D")),
            DateTime item => ("datetime", item.ToString("O", CultureInfo.InvariantCulture)),
            TimeSpan item => ("timespan", item.ToString("c", CultureInfo.InvariantCulture)),
            Enum item => ("string", item.ToString()),
            _ => throw new NotSupportedException($"Unsupported setting type: {value.GetType().FullName}.")
        };

        writer.WriteString("Type", type);
        writer.WriteString("Value", text);
    }

    /// <summary>Reads a value using its stable type identifier.</summary>
    /// <param name="reader">The source value reader.</param>
    /// <param name="depth">The current nesting depth.</param>
    /// <returns>The reconstructed setting value.</returns>
    private static object? ReadValue(FormatReaderBase reader, int depth)
    {
        ValidateDepth(depth);
        string type = ReadRequiredString(reader, "Type");

        if (type == "null")
            return null;

        if (type == "object")
            return ReadDictionary(reader, depth);

        if (type == "array")
        {
            FormatReaderBase[] entries = ReadEntries(reader);
            var values = new object?[entries.Length];

            for (int i = 0; i < entries.Length; i++)
                values[i] = ReadValue(entries[i], depth + 1);

            return values;
        }

        string value = ReadRequiredString(reader, "Value");
        CultureInfo culture = CultureInfo.InvariantCulture;

        return type switch
        {
            "string" => value,
            "bool" => bool.Parse(value),
            "byte" => byte.Parse(value, culture),
            "sbyte" => sbyte.Parse(value, culture),
            "int16" => short.Parse(value, culture),
            "uint16" => ushort.Parse(value, culture),
            "int32" => int.Parse(value, culture),
            "uint32" => uint.Parse(value, culture),
            "int64" => long.Parse(value, culture),
            "uint64" => ulong.Parse(value, culture),
            "single" => float.Parse(value, NumberStyles.Float, culture),
            "double" => double.Parse(value, NumberStyles.Float, culture),
            "decimal" => decimal.Parse(value, culture),
            "char" => char.Parse(value),
            "guid" => Guid.ParseExact(value, "D"),
            "datetime" => DateTime.ParseExact(value, "O", culture, DateTimeStyles.RoundtripKind),
            "timespan" => TimeSpan.ParseExact(value, "c", culture),
            _ => throw new InvalidDataException($"Unsupported settings value type: {type}.")
        };
    }

    /// <summary>Reads and validates the expected number of structured entries.</summary>
    /// <param name="reader">The containing document reader.</param>
    /// <returns>The structured entry readers.</returns>
    private static FormatReaderBase[] ReadEntries(FormatReaderBase reader)
    {
        int count = reader.ReadInt32("Count", -1);

        if (count < 0 || !reader.Contains("Entries"))
            throw new InvalidDataException("Invalid settings entry collection.");

        FormatReaderBase[] entries = reader.ReadArray("Entries");

        if (entries.Length != count)
            throw new InvalidDataException("The settings entry count does not match the document.");

        return entries;
    }

    /// <summary>Reads a required string, rejecting missing or incompatible values.</summary>
    /// <param name="reader">The source document reader.</param>
    /// <param name="key">The required field name.</param>
    /// <returns>The field value.</returns>
    private static string ReadRequiredString(FormatReaderBase reader, string key) =>
        reader.ReadString(key) ?? throw new InvalidDataException($"Missing settings field: {key}.");

    /// <summary>Checks that a settings document does not exceed its supported nesting depth.</summary>
    /// <param name="depth">The current nesting depth.</param>
    private static void ValidateDepth(int depth)
    {
        if (depth > MAX_DEPTH)
            throw new InvalidDataException("The settings nesting depth exceeds the supported limit.");
    }
}

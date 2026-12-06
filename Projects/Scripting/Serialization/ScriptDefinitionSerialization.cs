using System;
using System.Text;
using System.Text.Json;

namespace Sachssoft.Engine.Scripting;

/// <summary>Provides optional explicit JSON serialization of script asset definitions without reflection.</summary>
/// <remarks>References are preserved without resolution. Binary payloads are base64 encoded, not encrypted.</remarks>
public static class ScriptDefinitionSerialization
{
    /// <summary>Defines the version of the serialized definition schema.</summary>
    private const int SchemaVersion = 1;

    /// <summary>Decodes UTF-8 without silently replacing invalid source bytes.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Writes an authored script definition as a JSON object.</summary>
    /// <param name="writer">Destination JSON writer.</param>
    /// <param name="definition">Definition to serialize.</param>
    public static void Write(Utf8JsonWriter writer, ScriptDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(definition);
        var source = definition.Source;

        writer.WriteStartObject();
        writer.WriteNumber("schemaVersion", SchemaVersion);
        writer.WriteString("id", definition.Id);
        writer.WriteString("engineId", definition.EngineId);
        writer.WriteString("format", source.Format == ScriptDataFormat.Source ? "source" : "binary");

        if (source.FormatVersion != null)
            writer.WriteString("formatVersion", source.FormatVersion);

        if (source.StorageMode == ScriptStorageMode.Reference)
        {
            writer.WriteString("reference", source.Reference);
        }
        else
        {
            var data = source.Data!;

            if (data.Format == ScriptDataFormat.Source && TryDecodeText(data, out var text))
                writer.WriteString("text", text);
            else
                writer.WriteBase64String("data", data.Bytes);
        }

        writer.WriteEndObject();
    }

    /// <summary>Reads an authored definition without loading or executing its script.</summary>
    /// <param name="element">Serialized JSON object.</param>
    /// <returns>The reconstructed immutable definition.</returns>
    /// <exception cref="JsonException">The schema, field values or storage combination are invalid.</exception>
    public static ScriptDefinition Read(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("schemaVersion", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int schema) || schema != SchemaVersion)
            throw new JsonException("Unsupported script definition schema.");

        string id = ReadRequiredString(element, "id");
        string engineId = ReadRequiredString(element, "engineId");
        var format = ReadRequiredString(element, "format") switch
        {
            "source" => ScriptDataFormat.Source,
            "binary" => ScriptDataFormat.Binary,
            _ => throw new JsonException("Unsupported script payload format.")
        };
        string? formatVersion = null;

        if (element.TryGetProperty("formatVersion", out var versionElement))
        {
            if (versionElement.ValueKind != JsonValueKind.String)
                throw new JsonException("Invalid script format version.");

            formatVersion = versionElement.GetString();
        }

        bool hasReference = element.TryGetProperty("reference", out var reference);
        bool hasText = element.TryGetProperty("text", out var text);
        bool hasData = element.TryGetProperty("data", out var data);
        int locations = (hasReference ? 1 : 0) + (hasText ? 1 : 0) + (hasData ? 1 : 0);

        if (locations != 1)
            throw new JsonException("A script must contain exactly one payload location.");

        ScriptSource source;

        if (hasReference)
        {
            if (reference.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(reference.GetString()))
                throw new JsonException("Invalid script reference.");

            source = ScriptSource.FromReference(reference.GetString()!, format, formatVersion);
        }
        else if (hasText)
        {
            if (format != ScriptDataFormat.Source || text.ValueKind != JsonValueKind.String)
                throw new JsonException("Only source scripts can contain a text payload.");

            source = ScriptSource.FromData(ScriptData.FromText(text.GetString()!, formatVersion));
        }
        else
        {
            if (data.ValueKind != JsonValueKind.String || !data.TryGetBytesFromBase64(out var bytes))
                throw new JsonException("Invalid script payload bytes.");

            source = ScriptSource.FromData(new ScriptData(format, bytes, formatVersion));
        }

        return new ScriptDefinition(id, engineId, source);
    }

    /// <summary>Reads a required non-empty string field.</summary>
    /// <param name="element">Containing object.</param>
    /// <param name="name">Field name.</param>
    /// <returns>The validated field value.</returns>
    private static string ReadRequiredString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
            throw new JsonException($"Missing or invalid script field '{name}'.");

        return value.GetString()!;
    }

    /// <summary>Attempts to decode source bytes without changing their representation.</summary>
    /// <param name="data">Source data.</param>
    /// <param name="text">Decoded UTF-8 text, or null when the encoding is different.</param>
    /// <returns>True when the bytes contain valid UTF-8.</returns>
    private static bool TryDecodeText(ScriptData data, out string? text)
    {
        try
        {
            text = StrictUtf8.GetString(data.Bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            text = null;
            return false;
        }
    }
}

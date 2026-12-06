using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Sachssoft.Engine.Scripting;

/// <summary>Provides optional JSON serialization for ordered script component configurations.</summary>
/// <remarks>The application owns the stream, trust policy and size limits. No script is resolved or executed.</remarks>
public static class ScriptComponentSerialization
{
    /// <summary>Defines the version of the component configuration schema.</summary>
    private const int SchemaVersion = 1;

    /// <summary>Writes a component configuration to an application-owned stream.</summary>
    /// <param name="stream">Writable destination stream.</param>
    /// <param name="definition">Configuration to serialize.</param>
    public static void Write(Stream stream, ScriptComponentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(definition);

        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        Write(writer, definition);
        writer.Flush();
    }

    /// <summary>Writes a component configuration into an existing JSON document.</summary>
    /// <param name="writer">Destination JSON writer.</param>
    /// <param name="definition">Configuration to serialize.</param>
    public static void Write(Utf8JsonWriter writer, ScriptComponentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(definition);

        writer.WriteStartObject();
        writer.WriteNumber("schemaVersion", SchemaVersion);
        writer.WriteBoolean("isEnabled", definition.IsEnabled);
        writer.WriteBoolean("allowNonGameExecution", definition.AllowNonGameExecution);
        writer.WriteBoolean("enableDrawCallback", definition.EnableDrawCallback);
        writer.WriteStartArray("scripts");

        foreach (var attachment in definition.Scripts)
        {
            writer.WriteStartObject();
            writer.WriteBoolean("isEnabled", attachment.IsEnabled);
            writer.WritePropertyName("script");
            ScriptDefinitionSerialization.Write(writer, attachment.Script);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>Reads a component configuration from an application-owned stream.</summary>
    /// <param name="stream">Readable source stream.</param>
    /// <returns>The validated authored configuration.</returns>
    public static ScriptComponentDefinition Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var document = JsonDocument.Parse(stream);
        return Read(document.RootElement);
    }

    /// <summary>Reads a component configuration embedded in an existing JSON document.</summary>
    /// <param name="element">JSON object containing the component configuration.</param>
    /// <returns>The validated configuration.</returns>
    /// <exception cref="JsonException">The schema or attachment configuration is invalid.</exception>
    public static ScriptComponentDefinition Read(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("schemaVersion", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int schema) || schema != SchemaVersion ||
            !element.TryGetProperty("scripts", out var scripts) || scripts.ValueKind != JsonValueKind.Array)
            throw new JsonException("Unsupported script component schema.");

        bool isEnabled = ReadBoolean(element, "isEnabled");
        bool allowNonGameExecution = ReadBoolean(element, "allowNonGameExecution");
        bool enableDrawCallback = ReadBoolean(element, "enableDrawCallback");
        var entries = new List<ScriptAttachmentDefinition>();
        var ids = new HashSet<string>(StringComparer.Ordinal);

        foreach (var item in scripts.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("script", out var script))
                throw new JsonException("Invalid script attachment.");

            var definition = ScriptDefinitionSerialization.Read(script);

            if (!ids.Add(definition.Id))
                throw new JsonException($"Duplicate script identifier '{definition.Id}'.");

            entries.Add(new ScriptAttachmentDefinition(definition, ReadBoolean(item, "isEnabled")));
        }

        return new ScriptComponentDefinition(entries, isEnabled, allowNonGameExecution, enableDrawCallback);
    }

    /// <summary>Reads a required Boolean configuration field.</summary>
    /// <param name="element">Containing JSON object.</param>
    /// <param name="name">Field name.</param>
    /// <returns>The validated Boolean value.</returns>
    private static bool ReadBoolean(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) ||
            (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False))
            throw new JsonException($"Missing or invalid script configuration field '{name}'.");

        return value.GetBoolean();
    }
}

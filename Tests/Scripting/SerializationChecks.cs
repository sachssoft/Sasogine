using Sachssoft.Engine.Scripting;
using System.Text.Json;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Verifies versioned configuration persistence without resolving or executing scripts.</summary>
internal static class SerializationChecks
{
    /// <summary>Checks text, binary, non-UTF-8 source, external references and malformed input.</summary>
    public static void Run()
    {
        var entries = new[]
        {
            Entry("text", ScriptSource.FromData(ScriptData.FromText("return \"Grüße\"\n", "source-v1"))),
            Entry("binary", ScriptSource.FromData(new ScriptData(ScriptDataFormat.Binary, new byte[] { 0, 1, 255 }, "test-v1")), false),
            Entry("raw", ScriptSource.FromData(new ScriptData(ScriptDataFormat.Source, new byte[] { 255, 254 }))),
            Entry("reference", ScriptSource.FromReference("scripts/test", ScriptDataFormat.Source))
        };
        var definition = new ScriptComponentDefinition(entries, false, true, true);

        using var stream = new MemoryStream();
        ScriptComponentSerialization.Write(stream, definition);
        stream.Position = 0;
        var restored = ScriptComponentSerialization.Read(stream);
        Check.Require(!restored.IsEnabled && restored.AllowNonGameExecution && restored.EnableDrawCallback, "Component flags failed round-trip.");
        Check.Require(restored.Scripts.Count == entries.Length, "Attachment count changed.");

        for (int i = 0; i < entries.Length; i++)
        {
            var original = entries[i];
            var copy = restored.Scripts[i];
            Check.Require(original.IsEnabled == copy.IsEnabled && original.Script.Id == copy.Script.Id &&
                original.Script.EngineId == copy.Script.EngineId, "Attachment identity, order or flags changed.");
            var expected = original.Script.Source;
            var actual = copy.Script.Source;
            Check.Require(expected.StorageMode == actual.StorageMode && expected.Format == actual.Format &&
                expected.FormatVersion == actual.FormatVersion && expected.Reference == actual.Reference, "Source metadata changed.");

            if (expected.Data != null)
                Check.Require(actual.Data != null && expected.Data.Bytes.SequenceEqual(actual.Data.Bytes), "Inline bytes changed.");
        }

        var engine = new TestEngine();
        var registry = new ScriptEngineRegistry();
        registry.Register(engine);
        var resolver = new TestResolver();

        using var component = new ScriptComponent(new ScriptService(registry, resolver), new ScriptHost(new TestProvider()));
        component.ApplyDefinition(restored);
        var captured = component.CaptureDefinition();
        Check.Require(captured.Scripts.Count == 4 && !captured.IsEnabled && captured.AllowNonGameExecution && captured.EnableDrawCallback,
            "Applying and capturing configuration lost settings.");
        Check.Require(engine.Instances.Count == 0 && resolver.Count == 0, "Configuration accessed an interpreter or resolver.");
        Check.Throws<ArgumentException>(() => new ScriptComponentDefinition(new[] { entries[0], entries[0] }));

        using var invalidSchema = JsonDocument.Parse("""{ "schemaVersion": 99 }""");
        Check.Throws<JsonException>(() => ScriptComponentSerialization.Read(invalidSchema.RootElement));

        using var invalidPayload = JsonDocument.Parse("""
            { "schemaVersion": 1, "id": "invalid", "engineId": "test", "format": "source", "text": "a", "reference": "b" }
            """);
        Check.Throws<JsonException>(() => ScriptDefinitionSerialization.Read(invalidPayload.RootElement));

        using var invalidBase64 = JsonDocument.Parse("""
            { "schemaVersion": 1, "id": "invalid", "engineId": "test", "format": "binary", "data": "!" }
            """);
        Check.Throws<JsonException>(() => ScriptDefinitionSerialization.Read(invalidBase64.RootElement));
    }

    /// <summary>Creates a test attachment using the supplied payload.</summary>
    /// <param name="id">Unique attachment identifier.</param>
    /// <param name="source">Fixture payload descriptor.</param>
    /// <param name="enabled">Authored enable flag.</param>
    /// <returns>The immutable attachment configuration.</returns>
    private static ScriptAttachmentDefinition Entry(string id, ScriptSource source, bool enabled = true) =>
        new(new ScriptDefinition(id, "test", source), enabled);
}

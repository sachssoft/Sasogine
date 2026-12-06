using Sachssoft.Engine;
using Sachssoft.Engine.Properties;

var registry = new CustomPropertyRegistry();
var definition = new EngineObjectDefinition();
var first = new TestObject(definition);
var second = new TestObject(definition);

Require(first.CustomProperties == null && definition.CustomProperties == null, "Storage must be allocated only when requested.");
Require(!first.TryReadScriptProperty("Health", out _), "Default access must be denied.");

definition.AreCustomPropertiesEnabled = true;
definition.IsScriptingEnabled = true;
var properties = definition.GetOrCreateCustomProperties();
properties.Add(new CustomPropertyDefinition("Health", registry.Get("Integer"), 100, scriptAccess: CustomPropertyAccess.ReadWrite));
properties.Add(new CustomPropertyDefinition("Secret", registry.Get("String"), "hidden", isSerializable: false));
properties.Add(new CustomPropertyDefinition("Samples", registry.Get("IntegerArray"), new[] { 1, 2 }, scriptAccess: CustomPropertyAccess.Read));
first.Load();
await second.LoadAsync();

Require(first.TryWriteScriptProperty("Health", 75), "Authorized writes must succeed.");
Require(first.TryReadScriptProperty("Health", out var health) && object.Equals(health, 75), "Runtime value must change.");
Require(second.TryReadScriptProperty("Health", out health) && object.Equals(health, 100), "Runtime instances must not share values.");
Require(object.Equals(properties["Health"].Value, 100), "Runtime writes must not alter authored data.");
Require(!first.TryWriteScriptProperty("Health", "75"), "Invalid types must be rejected.");
Require(!first.TryReadScriptProperty("Secret", out _), "Unspecified script permissions must deny access.");
Require(!first.TryWriteScriptProperty("Samples", new[] { 9 }), "Read-only properties must deny writes.");

Require(first.TryReadScriptProperty("Samples", out var samples) && samples is int[], "Array must be script-readable.");
((int[])samples!)[0] = 9;
Require(first.TryReadScriptProperty("Samples", out samples) && ((int[])samples)[0] == 1, "Script reads must not expose mutable storage.");
first.IsScriptingEnabled = false;
Require(!first.TryReadScriptProperty("Health", out _), "Object script gate must deny access.");
first.IsScriptingEnabled = true;
first.AreCustomPropertiesEnabled = false;
Require(!first.TryWriteScriptProperty("Health", 50), "Disabled custom properties must deny access.");
first.AreCustomPropertiesEnabled = true;

var runtime = first.CustomProperties ?? throw new InvalidOperationException("Runtime storage missing.");
runtime["Health"].IsEnabled = false;
Require(!first.TryReadScriptProperty("Health", out _), "Disabled property must deny access.");
Require(runtime.GetSerializableProperties().Any(p => p.Name == "Health"), "Disabled properties must remain serializable.");
Require(!runtime.GetSerializableProperties().Any(p => p.Name == "Secret"), "Excluded properties must not be serialized.");
runtime["Health"].IsEnabled = true;
Require(first.TryReadScriptProperty("Health", out health) && object.Equals(health, 75), "Disabling must preserve values.");
first.Reload();
Require(first.TryReadScriptProperty("Health", out health) && object.Equals(health, 100), "Reload must apply authored values.");
Sachssoft.Sasogine.CustomPropertyTests.ValueChecks.Run();
Console.WriteLine("All custom property regression checks passed.");

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

/// <summary>Minimal definition-driven object for graphics-free property regression checks.</summary>
internal sealed class TestObject : EngineObject<EngineObjectDefinition>
{
    /// <summary>Initializes an object using the supplied authored definition.</summary>
    /// <param name="definition">The shared authored definition.</param>
    public TestObject(EngineObjectDefinition definition) : base(definition)
    {
    }
}

using Sachssoft.Engine.Properties;
using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Verifies explicit property and application function access.</summary>
internal static class HostChecks
{
    /// <summary>Checks permission gates, type validation and independent mutable values.</summary>
    public static void Run()
    {
        var provider = new TestProvider();
        var types = new CustomPropertyRegistry();
        var properties = provider.GetOrCreateCustomProperties();
        var health = properties.Add(new CustomPropertyDefinition("health", types.Get("Integer"), 100,
            scriptAccess: CustomPropertyAccess.Read));
        var inventory = properties.Add(new CustomPropertyDefinition("inventory", types.Get("IntegerArray"), new[] { 1, 2 },
            scriptAccess: CustomPropertyAccess.ReadWrite));
        properties.Add(new CustomPropertyDefinition("private", types.Get("Integer"), 3));
        var functions = new ScriptFunctionRegistry();
        functions.Register("answer", _ => 42);
        var host = new ScriptHost(provider, functions);

        Check.Require(!host.TryReadProperty("health", out _), "Disabled host exposed a property.");
        Check.Require(!host.TryInvokeFunction("answer", Array.Empty<object?>(), out _), "Disabled host executed a function.");
        provider.IsScriptingEnabled = true;
        Check.Require(!host.TryReadProperty("health", out _), "Disabled property collection was exposed.");
        provider.AreCustomPropertiesEnabled = true;
        Check.Require(host.TryReadProperty("health", out var value) && value is 100, "Readable property was denied.");
        Check.Require(!host.TryWriteProperty("health", 50), "Read-only property was modified.");
        Check.Require(!host.TryReadProperty("private", out _), "Default property permissions were not denied.");
        health.ScriptAccess = CustomPropertyAccess.ReadWrite;
        Check.Require(!host.TryWriteProperty("health", "invalid"), "Invalid type was accepted.");
        Check.Require(host.TryWriteProperty("health", 50) && health.Value is 50, "Valid write was denied.");
        health.IsEnabled = false;
        Check.Require(!host.TryReadProperty("health", out _) && !host.TryWriteProperty("health", 90), "Disabled property was exposed.");
        var replacement = new[] { 4, 5 };
        Check.Require(host.TryWriteProperty("inventory", replacement), "Array write was denied.");
        replacement[0] = 9;
        Check.Require(host.TryReadProperty("inventory", out var array) && array is int[], "Array read was denied.");
        ((int[])array!)[0] = 8;
        Check.Require(((int[])inventory.Value)[0] == 4, "Mutable property storage leaked.");
        Check.Require(host.TryInvokeFunction("answer", Array.Empty<object?>(), out var result) && result is 42, "Registered function failed.");
        Check.Require(!host.TryInvokeFunction("unknown", Array.Empty<object?>(), out _), "Unknown function executed.");
        Check.Require(functions.Remove("answer") && !host.GetFunctionNames().Any(), "Revoked function remained visible.");
    }
}

using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Verifies engine registration, reference resolution and export compilation.</summary>
internal static class ServiceChecks
{
    /// <summary>Checks service contracts without executing any real scripts.</summary>
    public static void Run()
    {
        var engine = new TestEngine();
        var registry = new ScriptEngineRegistry();
        registry.Register(engine);
        Check.Throws<ArgumentException>(() => registry.Register(new TestEngine()));
        var resolver = new TestResolver();
        var service = new ScriptService(registry, resolver);
        var provider = new TestProvider();
        var host = new ScriptHost(provider);
        var definition = new ScriptDefinition("external", engine.Id, ScriptSource.FromReference("scripts/test", ScriptDataFormat.Source));

        Check.Require(!service.TryCreateInstance(definition, host, out _) && resolver.Count == 0, "Disabled host resolved a script.");
        provider.IsScriptingEnabled = true;
        var compiled = service.Compile(definition);
        Check.Require(compiled.Format == ScriptDataFormat.Binary && compiled.FormatVersion == "test-v1" &&
            compiled.Bytes.SequenceEqual(new byte[] { 1, 2, 3 }), "Unexpected compiled payload.");
        Check.Require(engine.Instances.Count == 0 && resolver.Count == 1, "Compilation instantiated a script.");

        using var first = service.CreateInstance(definition, host);

        using var second = service.CreateInstance(definition, host);
        Check.Require(!ReferenceEquals(first, second) && resolver.Count == 3, "Runtime instances were not independent.");
        Check.Require(!first.TryInvoke("Missing", Array.Empty<object?>(), out _), "Missing callback was executed.");
        provider.IsScriptingEnabled = false;
        Check.Require(!first.TryInvoke(ScriptLifecycle.Update, new object?[] { 1f }, out _), "Revoked host executed a callback.");
        provider.IsScriptingEnabled = true;

        var missing = new ScriptDefinition("missing", "unknown", definition.Source);
        var error = Check.Throws<ScriptException>(() => service.CreateInstance(missing, host));
        Check.Require(error.Operation == ScriptOperation.Resolve && ReferenceEquals(error.Definition, missing), "Missing engine diagnostic lost context.");
        var denied = new ScriptDefinition("denied", engine.Id, ScriptSource.FromReference("unauthorized", ScriptDataFormat.Source));
        error = Check.Throws<ScriptException>(() => service.CreateInstance(denied, host));
        Check.Require(error.Operation == ScriptOperation.Resolve, "Resolver failure was misclassified.");
    }
}

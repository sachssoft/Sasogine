using Sachssoft.Engine.Components;
using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Verifies lazy activation, lifecycle order and per-attachment fault recovery.</summary>
internal static class ComponentChecks
{
    /// <summary>Exercises component behavior using a deterministic recording engine.</summary>
    public static void Run()
    {
        var engine = new TestEngine();
        var registry = new ScriptEngineRegistry();
        registry.Register(engine);
        var provider = new TestProvider();

        using var component = new ScriptComponent(new ScriptService(registry), new ScriptHost(provider));
        var collection = new ComponentCollection();
        collection.Add(component);
        Check.Throws<InvalidOperationException>(() => collection.Add(component));
        var firstDefinition = new ScriptDefinition("first", engine.Id, ScriptSource.FromData(ScriptData.FromText("first")));
        var secondDefinition = new ScriptDefinition("second", engine.Id, ScriptSource.FromData(ScriptData.FromText("second")));
        var first = component.Add(firstDefinition);
        var second = component.Add(secondDefinition, false);
        Check.Throws<ArgumentException>(() => component.Add(firstDefinition));
        Check.Require(!component.AllowNonGameExecution && !component.EnableDrawCallback, "Optional execution modes defaulted to enabled.");

        collection.LoadAll();
        Check.Require(engine.Instances.Count == 0, "Loading a component instantiated scripts.");
        component.Update(0.1f);
        Check.Require(engine.Instances.Count == 0, "Disabled host instantiated scripts.");
        provider.IsScriptingEnabled = true;
        component.Update(0.1f);
        Check.Require(engine.Calls.SequenceEqual(new[] { "first:Awake", "first:OnEnable", "first:Start", "first:Update" }),
            "Initial callback order differed from the lifecycle contract.");
        Check.Require(first.IsActive && !second.IsInstantiated, "Disabled attachment was activated.");
        component.SetScriptEnabled("second", true);
        component.Update(0.1f);
        Check.Require(engine.Instances[0].UpdateCount == 2 && engine.Instances[1].UpdateCount == 1, "Runtime state was shared.");
        int created = engine.Instances.Count;
        component.SetScriptEnabled("first", false);
        Check.Require(!first.IsActive && first.IsInstantiated && engine.Calls[^1] == "first:OnDisable", "Disable discarded state or skipped notification.");
        component.SetScriptEnabled("first", true);
        component.Update(0.1f);
        Check.Require(engine.Instances.Count == created && engine.Instances[0].UpdateCount == 3, "Re-enable replaced the runtime instance.");
        Check.Require(engine.Calls.Count(call => call == "first:Start") == 1, "Start ran twice for one instance.");
        component.FixedUpdate(0.02f);
        component.LateUpdate(0.1f);
        Check.Require(engine.Calls.TakeLast(4).SequenceEqual(new[] { "first:FixedUpdate", "second:FixedUpdate",
            "first:LateUpdate", "second:LateUpdate" }), "Explicit update phases were not dispatched in order.");
        Check.Require(component.InvokeEvent("Custom", Array.Empty<object?>()) == 2, "Custom event did not reach both scripts.");
        Check.Require(component.InvokeEvent("Missing", Array.Empty<object?>()) == 0, "Absent callbacks counted as executed.");
        Check.Throws<ArgumentException>(() => component.InvokeEvent(ScriptLifecycle.Update, Array.Empty<object?>()));
        Check.Throws<ArgumentOutOfRangeException>(() => component.Update(float.NaN));
        Check.Throws<InvalidOperationException>(() => component.ApplyDefinition(component.CaptureDefinition()));

        ScriptDiagnostic? diagnostic = null;
        component.DiagnosticReported += (_, _) => throw new InvalidOperationException("Observer fault.");
        component.DiagnosticReported += (_, value) => diagnostic = value;
        engine.FailingId = "first";
        int secondUpdates = engine.Instances[1].UpdateCount;
        component.Update(0.1f);
        Check.Require(first.IsFaulted && first.IsEnabled && !first.IsInstantiated && engine.Instances[0].IsDisposed,
            "Faulted attachment retained runtime state or changed its authored flag.");
        Check.Require(diagnostic is { Operation: ScriptOperation.Callback, CallbackName: ScriptLifecycle.Update, Line: 12, Column: 4 } &&
            diagnostic.Definition.Id == "first", "Fault diagnostic lost callback or source position.");
        Check.Require(first.LastDiagnostic?.Error is AggregateException, "Observer failure was lost.");
        Check.Require(engine.Instances[1].UpdateCount == secondUpdates + 1, "Fault prevented the healthy attachment from updating.");
        component.Update(0.1f);
        Check.Require(engine.Instances.Count == created, "Faulted attachment retried automatically.");
        engine.FailingId = null;
        Check.Require(component.ResetScriptFault("first"), "Fault reset failed.");
        component.Update(0.1f);
        Check.Require(first.IsActive && !first.IsFaulted && engine.Instances.Count == created + 1, "Explicit retry did not recreate state.");

        int calls = engine.Calls.Count;
        provider.IsScriptingEnabled = false;
        component.Update(0.1f);
        Check.Require(!first.IsActive && !second.IsActive && engine.Calls.Count == calls, "Revoked host executed cleanup callbacks.");
        provider.IsScriptingEnabled = true;
        component.Update(0.1f);
        collection.UnloadAll();
        Check.Require(engine.Calls.TakeLast(6).SequenceEqual(new[] { "first:OnDisable", "first:OnDestroy", "first:dispose",
            "second:OnDisable", "second:OnDestroy", "second:dispose" }), "Unload did not preserve cleanup order.");
        Check.Require(engine.Instances.All(instance => instance.IsDisposed) && !component.IsLoaded, "Unload leaked interpreter resources.");
        collection.Remove(component);
    }
}

using Sachssoft.Engine.Scripting;
using System.Diagnostics;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Measures allocations and elapsed time for loaded components with a disabled host.</summary>
internal static class PerformanceChecks
{
    /// <summary>Runs a warmed, deterministic disabled-host workload without interpreter execution.</summary>
    internal static void Run()
    {
        const int componentCount = 1000;
        const int frames = 1000;
        var provider = new TestProvider();
        var service = new ScriptService(new ScriptEngineRegistry());
        var definition = new ScriptDefinition("disabled", "unregistered", ScriptSource.FromData(ScriptData.FromText("")));
        var components = new ScriptComponent[componentCount];

        for (int i = 0; i < components.Length; i++)
        {
            var component = new ScriptComponent(service, new ScriptHost(provider));
            component.Add(definition);
            component.Load();
            components[i] = component;
        }

        for (int frame = 0; frame < 100; frame++)
        {
            foreach (var component in components)
                component.Update(.016f);
        }

        for (int sample = 0; sample < 5; sample++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();

            for (int frame = 0; frame < frames; frame++)
            {
                foreach (var component in components)
                    component.Update(.016f);
            }

            double milliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Console.WriteLine(FormattableString.Invariant(
                $"disabled-host sample={sample} components={componentCount} frames={frames} elapsedMs={milliseconds:F3} allocatedBytes={allocated}"));
        }

        foreach (var component in components)
            component.Dispose();

        RunActive();
    }

    /// <summary>Measures active dispatch with three independent scripts per component and callback logging disabled.</summary>
    private static void RunActive()
    {
        const int componentCount = 1000;
        const int frames = 100;
        var engine = new TestEngine { RecordCalls = false };
        var registry = new ScriptEngineRegistry();
        registry.Register(engine);
        var service = new ScriptService(registry);
        var provider = new TestProvider { IsScriptingEnabled = true };
        var components = new ScriptComponent[componentCount];

        for (int i = 0; i < components.Length; i++)
        {
            var component = new ScriptComponent(service, new ScriptHost(provider));

            for (int script = 0; script < 3; script++)
                component.Add(new ScriptDefinition($"script-{script}", engine.Id, ScriptSource.FromData(ScriptData.FromText(""))));

            component.Load();
            components[i] = component;
        }

        for (int frame = 0; frame < 100; frame++)
        {
            foreach (var component in components)
                component.Update(.016f);
        }

        for (int sample = 0; sample < 5; sample++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();

            for (int frame = 0; frame < frames; frame++)
            {
                foreach (var component in components)
                    component.Update(.016f);
            }

            double milliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Console.WriteLine(FormattableString.Invariant(
                $"active-host sample={sample} components={componentCount} scriptsPerComponent=3 frames={frames} elapsedMs={milliseconds:F3} allocatedBytes={allocated}"));
        }

        Check.Require(engine.Instances.Count == componentCount * 3 && engine.Instances.All(instance => instance.UpdateCount == 600),
            "Active performance workload did not invoke every independent attachment.");

        foreach (var component in components)
            component.Dispose();

        Check.Require(engine.Instances.All(instance => instance.IsDisposed), "Active performance workload leaked script instances.");
    }
}

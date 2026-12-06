using Sachssoft.Sasogine.ScriptingTests;

if (args.Contains("--performance"))
{
    Sachssoft.Sasogine.ScriptingTests.PerformanceChecks.Run();
    return;
}

HostChecks.Run();
ServiceChecks.Run();
ComponentChecks.Run();
SerializationChecks.Run();
Console.WriteLine("All scripting regression checks passed.");

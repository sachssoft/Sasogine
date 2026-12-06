using Sachssoft.Sasogine.ScriptingTests;

HostChecks.Run();
ServiceChecks.Run();
ComponentChecks.Run();
SerializationChecks.Run();
Console.WriteLine("All scripting regression checks passed.");

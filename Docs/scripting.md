# Sasogine Scripting

[Deutsch](scripting_DE.md)

## Architecture

Sasogine 0.15.0-alpha provides optional, language-independent scripting. Reference `Projects/Scripting/Sachssoft.Sasogine.Scripting.csproj` (or its matching package after release) only when needed. The core engine does not depend on Scripting. No Lua or Sachssoft Script interpreter, dynamic CLR binding, script editor or sandbox is included.

| Layer | Responsibility |
| --- | --- |
| Basic | Engine objects, components, custom properties and permission flags. |
| Scripting | Definitions, runtime contracts, host, service, components, serialization and diagnostics. |
| Separate language project | Implements `ScriptEngine`, `ScriptInstance` and optionally `ScriptCompiler`. |
| Application | Registers engines, grants permissions, resolves assets, exposes functions and manages lifecycle. |

The namespace is `Sachssoft.Engine.Scripting`. The deprecated World entity model is not required. Engine objects and application-owned objects can use `ICustomPropertyProvider` or supply their own restricted `IScriptHost`.

## Configure an owner

Create at most one script component per component collection. Unique attachment IDs are case-sensitive within that component; definitions can be shared across owners, while runtime instances remain independent.

This integration method accepts a trusted, already implemented language engine and an owner prepared for initialization. It deliberately enables scripting and registers one read-only property and one application function. Add properties only once; duplicate names are rejected.

```csharp
using Sachssoft.Engine.Components;
using Sachssoft.Engine.Properties;
using Sachssoft.Engine.Scripting;

static ScriptComponent ConfigureScripts(ICustomPropertyProvider owner,
    ComponentCollection components, ScriptEngine engine)
{
    owner.AreCustomPropertiesEnabled = true;
    owner.IsScriptingEnabled = true;
    var types = new CustomPropertyRegistry();
    owner.GetOrCreateCustomProperties().Add(
        new CustomPropertyDefinition("health", types.Get("Integer"), 100,
            scriptAccess: CustomPropertyAccess.Read));

    var functions = new ScriptFunctionRegistry();
    functions.Register("getMaxHealth", arguments =>
    {
        if (arguments.Count != 0)
            throw new ArgumentException("No arguments expected.");

        return 100;
    });

    var engines = new ScriptEngineRegistry();
    engines.Register(engine);
    var component = new ScriptComponent(new ScriptService(engines), new ScriptHost(owner, functions));
    components.Add(component);
    return component;
}
```

A Lua adapter could interpret the following illustrative Lua payload. Pass a compatible engine to the configuration method above.

```csharp
var data = ScriptData.FromText("function Update(dt) end");
var definition = new ScriptDefinition("movement", engine.Id, ScriptSource.FromData(data));
component.Add(definition);
components.LoadAll();
```

Call `LoadAll()`/`UnloadAll()` with the owner, or explicitly `Load()`/`Unload()` on independently managed components. Loading does not start scripts. Use `ComponentCollection.UpdateForEach(context)` and, if needed, `DrawForEach(context)` for scene dispatch; do not dispatch the same update again manually. Unload before removing a loaded component; dispose it when no longer needed.

## Permission and lifetime rules

- `IsScriptingEnabled` on the host permits execution. Revoking it blocks script callbacks and exposed functions, including cleanup callbacks. The adapter must still dispose its resources.
- `AreCustomPropertiesEnabled`, the provider's scripting flag, the property's `IsEnabled`, and its individual `ScriptAccess` all gate property access. Access defaults to `None`; `Read`, `Write` and `ReadWrite` can be granted explicitly. Writes must match the registered type and constraints; mutable values are copied.
- Function access is an explicit allowlist, separate from property access. Validate arguments and permissions inside each registered operation. Never expose unrestricted managed objects or arbitrary reflection, filesystem, network or process APIs.
- The component and individual attachments have separate enable flags. Disabling an attachment retains healthy interpreter state; re-enabling does not repeat `Awake` or `Start` for the same instance.
- Automatic scene callbacks run in Game mode by default. `AllowNonGameExecution` and `EnableDrawCallback` default to false. Explicit calls such as `Update(float)`, `FixedUpdate`, `LateUpdate` and `InvokeEvent` do not infer scene mode: the application must enforce its own editor/preview policy.
- These gates are not an interpreter sandbox. A language adapter must enforce safe value marshalling, CPU/memory limits, cancellation and safe library access. Never execute untrusted payloads solely because they deserialize successfully.

On first permitted dispatch: `Awake` → `OnEnable` → `Start` → requested callback. On normal reactivation only `OnEnable` repeats before the next callback. On permitted unload, active instances receive `OnDisable` followed by `OnDestroy`, then disposal. Callback names are optional and case-sensitive. Update/fixed/late callbacks receive elapsed seconds; Draw receives view index and view count, not a graphics device. Custom events use `InvokeEvent(name, arguments)`. Fixed and late update scheduling belongs to the application. Do not mutate or dispatch the component recursively from its callbacks. All operations run on the owning application thread.

## Source, references and publishing

`ScriptSource.FromData(ScriptData.FromText(text))` stores UTF-8 source inline in the asset configuration. `ScriptSource.FromData(new ScriptData(ScriptDataFormat.Binary, bytes, version))` stores engine-specific bytes. `ScriptSource.FromReference(reference, format, version)` stores only an application-owned identifier. Implement `IScriptSourceResolver` and pass it to `ScriptService` for resolution; validate paths, permissions and size limits. Inline serialized data is not a .NET EmbeddedResource.

An engine declares compatible formats and versions using `SupportsFormat`. If it provides a compiler, the export pipeline may use:

```csharp
var compiled = service.Compile(definition);
var published = new ScriptDefinition(definition.Id, definition.EngineId,
    ScriptSource.FromData(compiled));
```

Compilation creates no runtime instance and does not alter the authored definition. The application's publishing pipeline chooses source, compatible binary, or external reference and must not package private source accidentally. A binary format is not automatically portable, encrypted or resistant to reverse engineering. Do not embed secrets. No compiler is supplied by Sasogine.

## Serialization

`ScriptComponentDefinition` persists attachment order, IDs, engine IDs, storage forms, payloads, format versions and authored enable flags. Schema version 1 uses explicit JSON, with UTF-8 text or base64 bytes for inline data and a reference field for external data. Base64 is not encryption. Deserialization does not resolve or run scripts.

```csharp
using (var output = File.Create("scripts.json"))
{
    ScriptComponentSerialization.Write(output, component.CaptureDefinition());
}

using var input = File.OpenRead("scripts.json");
var configuration = ScriptComponentSerialization.Read(input);
component.Unload();
component.ApplyDefinition(configuration);
component.AllowNonGameExecution = false;
```

Review all execution flags and referenced assets before loading; the example disables non-game execution after applying configuration. Call `Load()` (or the owner's load cycle) later. The stream and input size limits belong to the application. Custom property persistence is separate; use `GetSerializableProperties()` and registered property type identifiers. Runtime instances, faults and current interpreter variables are not serialized.

## Diagnostics

Subscribe to `DiagnosticReported` for logging; its payload includes definition, operation, error, callback name and optional line/column provided by the adapter. A failed attachment is disposed and marked `IsFaulted`, without changing its authored `IsEnabled` flag. Other attachments continue. Inspect `LastDiagnostic` and call `ResetScriptFault(id)` outside callbacks after fixing the issue; the next permitted dispatch creates fresh state. Direct service calls throw contextual `ScriptException` on runtime or resolution failures. Observer failures are retained in the attachment diagnostic; observers must not mutate the component during notification.

## Regression checks

The executable tests use a deterministic fake runtime and in-memory resolver; no language interpreter or graphics device is created.

```powershell
dotnet run --project Tests/Scripting/Scripting.Tests.csproj
```

The suite covers property/function permissions, registration, independent runtime state, compilation, lazy activation, lifecycle order, fault recovery and JSON round-trips and validation. Scene-specific dispatch, real language integration and security/performance behavior still need application-level testing.

The timed Update, FixedUpdate and LateUpdate paths deactivate previously active attachments when the host disables scripting, without allocating callback arguments or invoking cleanup callbacks. Run the regression executable in Release with --performance to measure a warmed workload of 1,000 loaded components over 1,000 updates with a disabled host. This measures component dispatch overhead, independently of any interpreter.

The same performance command also measures 1,000 active components with three independent attachments each over 100 updates, using the test engine with callback logging disabled. Timed active dispatch currently allocates an argument array and boxed elapsed-time value per component update; these allocations are shared by its attachments.

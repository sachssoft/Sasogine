# Custom Properties

[Deutsch](custom_properties_DE.md)

Custom properties are an optional, language-neutral extension of engine objects and definitions. The Basic project contains the API; no scripting engine or editor is required.

## Configuration and runtime

```csharp
using Sachssoft.Engine;
using Sachssoft.Engine.Properties;

var registry = new CustomPropertyRegistry();
var definition = new EngineObjectDefinition
{
    AreCustomPropertiesEnabled = true,
    IsScriptingEnabled = true
};
definition.GetOrCreateCustomProperties().Add(
    new CustomPropertyDefinition("Health", registry.Get("Integer"), 100,
        scriptAccess: CustomPropertyAccess.ReadWrite));
```

Derive application objects from `EngineObject<TDefinition>` as usual. When a definition implements `ICustomPropertyProvider`, its collection and enable flags are copied before derived configuration executes during loading. Each loaded object owns its runtime values independently; reload reapplies the authored configuration. Applications with custom definitions can implement the optional interface themselves. Existing `IEngineObject` and `IEngineObjectDefinition` contracts are unchanged.

`CustomProperties` is null until storage has been allocated. `GetOrCreateCustomProperties()` allocates on demand without enabling access. Disabling either flag or a property leaves stored values intact. Trusted application code can edit values even while script access is disabled.

## Script access

Use `TryReadScriptProperty` and `TryWriteScriptProperty` on an `ICustomPropertyProvider`. Both require `AreCustomPropertiesEnabled`, `IsScriptingEnabled`, the property's `IsEnabled`, and the corresponding `CustomPropertyAccess` permission. Writes additionally validate the registered type. By default neither object flag nor script permissions are enabled. These flags authorize access; they do not execute scripts or sandbox an interpreter. A scripting adapter must expose only the guarded operations, not the underlying C# objects or collections.

## Types and serialization

The registry includes boolean, integer, long, float, double, string, geometry, color, reference identifiers and common primitive arrays and lists. Register application types explicitly by stable identifiers using `CustomPropertyType.Create<T>`. Register enums using their actual enum type. Mutable reference types require an independent copy delegate; structs with mutable references also require an appropriate copy delegate. `CreateArray<T>` and `CreateList<T>` copy individual elements via the provided element descriptor. Values are non-null; references are stored as application-resolved string identifiers, not live object references.

The application owns the storage format. Enumerate `GetSerializableProperties()` and persist each property's name, registered type identifier, initial value, current value and access settings as appropriate for the document or save format. Restore through the registered type and validated property API. Persist provider enable flags separately. Disabled properties remain serializable unless explicitly excluded. No automatic serializer or inspector UI is installed by this API.

# Control metadata generator

The generator lives in `Sachssoft.Sasogine.Analyzers` and runs at compile time. It
recognizes public Control subclasses, public properties backed by a
`StyleProperty<T>` (including same-class forwarding getters), and explicit
`ApplyStyle` switch keys and converter names. When a getter reads multiple style fields,
the generator resolves the field uniquely applied by the matching style key,
provided that the getter also reads it. It does not modify control behavior.

Use the optional `StylePropertyAttribute` on public style properties; it is
recommended even though recognition does not require the attribute. Only supply
additional information that cannot be inferred. Labels, descriptions and
categories use English. The XML summary is the default description. Numeric
hints are not runtime validation. Unrepresentable class fallback expressions are
reported as unavailable, not guessed. A nullable backing field may supply a
non-nullable, context-dependent public property; its null sentinel is not exposed
as a fixed metadata default.

```csharp
/// <summary>Gets or sets the logical text spacing.</summary>
[StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
public float TextSpacing
{
    get => _styleTextSpacing.Value;
    set => _styleTextSpacing.SetLocal(value);
}
```

Tools can request `registry.Metadata` from an existing `UIRegistry` to initialize
the built-in metadata lazily, then call `GetProperties(typeof(ToggleSwitch))` to
enumerate declared and inherited entries. `HasDefaultValue` distinguishes a known
null fallback from an unknown fallback. The effective skin value must still be
resolved from the active style chain; metadata is not the skin itself.

For a custom control project, reference the existing analyzer as an analyzer:

```xml
<ProjectReference Include="path/to/Sachssoft.Sasogine.Analyzers.csproj"
                  OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
```

The generated entry point is
`<AssemblyName>.Generated.ControlMetadataRegistration.Register(registry.Metadata)`.
Valid dotted assembly names are preserved without underscores. Incompatible
assembly names receive a deterministic encoded namespace, or projects may expose
a valid `ControlMetadataNamespace` MSBuild property via `CompilerVisibleProperty`. The generator emits one
`ControlMetadataRegistration.g.cs` and separate `*.properties.g.cs` files.
Partial controls receive their own registration method. Nonpartial third-party
controls use a generated registration helper instead. Call the entry point when loading
the custom metadata in the editor, not during normal game initialization. This
avoids module initializers and does not allocate metadata per control. Games that
never request metadata need not retain the registration path in a trimmed publish.
Concrete public non-generic controls with public parameterless constructors have
optional editor factories; abstract types only contribute metadata. Native AOT
and trimming still require testing with the actual publishing configuration.

Run the regression checks:

```sh
dotnet run --project Tests/ControlMetadataGenerator/ControlMetadataGenerator.Tests.csproj
```

Direct style lookups through `style.Values.TryGetValue` are also recognized when the application branch uniquely identifies its style field. A computed effective getter can be registered when its setter directly references that exact field. Generic control definitions without their own style keys continue to use their non-generic bases; no factory is generated for an open generic type.

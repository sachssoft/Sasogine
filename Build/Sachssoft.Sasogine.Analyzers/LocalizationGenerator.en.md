# Sasogine Localization Source Generator

[Deutsch](LocalizationGenerator.md) · English

The generator creates strongly typed C# keys from `.xdlt` templates and validates `.xdl` translations at build time. The generated code uses Sasogine's localization types.

## Configure the project

Add these groups to the project that will use the keys. The example assumes the two repositories are checked out next to each other. Adjust `SasogineRoot` and add the runtime reference if the project does not already reference Sasogine.

```xml
<PropertyGroup>
  <SasogineRoot>../Sasogine</SasogineRoot>
  <RootNamespace>Sample.Game</RootNamespace>
</PropertyGroup>

<ItemGroup>
  <ProjectReference Include="$(SasogineRoot)/Projects/Basic/Sachssoft.Sasogine.csproj" />
  <ProjectReference Include="$(SasogineRoot)/Build/Sachssoft.Sasogine.Analyzers/Sachssoft.Sasogine.Analyzers.csproj"
                    OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
  <CompilerVisibleProperty Include="RootNamespace" />
  <AdditionalFiles Include="Localization/**/*.xdlt;Localization/**/*.xdl" />
</ItemGroup>
```

`AdditionalFiles` passes the files to the generator. If the application loads translations from embedded resources at runtime, include those `.xdl` files as `EmbeddedResource` items as well.

## Create a template and translation

`Localization/editor.xdlt`

```xml
<dictionary name="Editor" language="en" namespace="Sample.Game.Localization">
  <section name="Menus">
    <item name="menu.title">Main Menu</item>
    <asset name="menu.logo" source="file">Images/logo_en.png</asset>
  </section>
</dictionary>
```

`Localization/editor.de.xdl`

```xml
<dictionary name="Editor" language="de">
  <item name="menu.title">Hauptmenü</item>
</dictionary>
```

- Both files require `name` and `language`. Translations use the same dictionary name and keys as the template. They may omit entries and can be flat or grouped in sections.
- `namespace` is optional in `.xdlt` files. The generator falls back to the project's `RootNamespace`, then to its assembly name.
- Sections can be nested and determine the generated C# class structure. The runtime key remains `menu.title`.
- The generator also emits an `EditorIds` class with compile-time string constants. Dots define the hierarchy independently of the sections. For example, `EditorIds.Menu.Title` is the constant `"menu.title"`. A key that is also a parent, such as `menu.file` alongside `menu.file.exit`, is available as `EditorIds.Menu.File.Key`.
- Translated composite-format text must use the same numeric argument indices as its template. Translation can reorder the arguments.

## Use the generated keys

After `dotnet build`, `EditorKeys` is available in the generated namespace. The existing `LocalizationManager` resolves registered translations at runtime.

```csharp
using Sample.Game.Localization;

string title = localization.GetValue(EditorKeys.Menus.MenuTitle);
var logoSource = localization.GetSource(EditorKeys.Menus.MenuLogo, EditorKeysResourceSources.Resolve);
```

When a text key is missing from the active language, the manager checks the configured fallback language and then uses the text from the `.xdlt` template. An asset entry contains the concrete resource source for its fallback. The application handles loading translations at runtime.

## Select resource sources

`source="file"` selects Sasogine's `LocalFileSource`. A custom source derives from `ResourceSourceBase`, has a public constructor that accepts a single `string`, and can declare an alias with `[ResourceSource("cloud")]`.

```xml
<asset name="menu.banner" source="cloud" provider="Acme.Sasogine.Cloud">banner.png</asset>
```

An alias resolves without qualification when exactly one visible source provides it. If several assemblies use the alias, set `provider` (or `assembly`) to the provider's assembly name without `.dll`. Duplicate aliases in the selected assembly are ambiguous as well. Generated factories call the resource constructors directly.

Use `source="embedded"` with the exact manifest resource name to open a resource in the project that contains the generated keys.

## Inspect the generated code

The generator names each output after its input file. For example, `editor.xdlt` produces `editor.xdlt.g.cs`. With `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>`, the .NET SDK writes it to the generator's output directory under `obj`.

A separate build step can copy the output next to `editor.xdlt`. If that project also runs the generator, exclude the copy from its `Compile` items so the class is compiled once.


Templates with the same filename in different directories receive unique generated source paths. Their declared namespaces and class names determine the public API; the first generated filename remains unchanged.

## Common diagnostics

| Code | Meaning |
|---|---|
| `SASLOC001` | The XML is invalid or the file could not be read. |
| `SASLOC002` | The dictionary structure or metadata is invalid. |
| `SASLOC003` | A key appears more than once in the same dictionary. |
| `SASLOC004` | Two elements generate the same C# name in the same scope. |
| `SASLOC005` | Multiple `.xdlt` files declare the same dictionary name. |
| `SASLOC006` | A resource source or provider is missing, unknown, or ambiguous. |
| `SASLOC007` | The template is missing, the language is duplicated, the key is unknown, or the entry kind or placeholders differ. |
| `SASLOC008` | The generated type name conflicts with another type. |

## Register dictionaries and language assets

`LocalizedDictionary.ReadXml` accepts both XDL dictionaries and the legacy `localization` format. Load `.xdlt` directly for the default language, with no duplicate translation file. Register streams through `LocalizedDictionaryAsset` when the dictionaries are managed by an `AssetStore`. After loading, register the parsed instances as a language entry and pass additional dictionaries to `LocalizationManager.Add`. Their keys must be distinct within the language.

Use the language-specific `GetSource` overload when registering asset variants in their language stores. Register variants under the same asset identifier and use `TryGetAsset<TAsset>` to obtain the active or fallback variant. After `LanguageChanged`, consumers can resolve a new variant at their next safe update boundary. The stores retain their assets and manage their load and unload lifecycle. Switching the selected language reuses their registered instances.

## Synchronize translations

```powershell
pwsh -File Tools/Validation/Sync-Translation.ps1 -Template Localization/editor.xdlt -Translation Localization/editor.de.xdl -Language de
```

By default the script reports missing and obsolete keys. Run it with `-Write` to create or synchronize the translation. It preserves current translations and resource metadata, copies defaults for new keys and removes obsolete entries. Build the consuming project to validate placeholders and source aliases against its actual references.

## Run the regression tests

Run `dotnet run --project Tests/LocalizationGenerator` and `dotnet run --project Tests/LocalizationRuntime` from the repository root. Add `-- --asset-lifecycle` to the runtime command on a graphics-capable host to exercise asset loading and unloading. The Windows CI job also publishes and runs the same runtime probe with trimming and Native AOT.

# Sasogine -- Programming and Architecture Guidelines

These guidelines describe Sasogine's fundamental architectural principle
for separating a `Definition` from an engine object.

The principle is comparable to architectural patterns such as MVVM: data
and its use are deliberately separated. Sasogine, however, uses its own
Definition/Engine model.

------------------------------------------------------------------------

## 1. Core Principle

Configurable data for an engine object is described by a `Definition`.

Where this data comes from is irrelevant to the architecture.

Examples:

-   Code
-   JSON
-   XML
-   Editor
-   Package
-   external data source

The important boundary is:

``` text
Any Source
    │
    ▼
Definition
    │
    ▼
Engine Object
```

Every engine object publicly exposes its associated `Definition`.

There are exactly two ways for an engine object to use definition data:

1.  **Live**
2.  **Applied**

**Live should generally be preferred.**

Applied should only be used when the engine object actually requires an
independent state that can evolve separately from its `Definition`.

------------------------------------------------------------------------

## 2. Live

With the Live model, the `Definition` is the direct and authoritative
data source for the engine object.

The engine object uses values directly from its `Definition`.

``` csharp
float zoom = camera.Definition.Zoom;
```

A change to the definition takes effect immediately:

``` csharp
camera.Definition.Zoom = 2f;
```

No additional transfer into a separate engine object state is required
for this value.

``` text
Definition.Zoom
      │
      ▼
Engine Object uses
the value directly
```

### Optional Engine Property

Because every engine object already provides public access to its
`Definition`, an additional property on the engine object is not
required.

It may, however, be provided as a convenience API:

``` csharp
public float Zoom => Definition.Zoom;
```

For example, both forms of access are then possible:

``` csharp
camera.Definition.Zoom
camera.Zoom
```

Such a property should preferably be get-only.

A writable proxy property is technically possible:

``` csharp
public float Zoom
{
    get => Definition.Zoom;
    set => Definition.Zoom = value;
}
```

However, it is not recommended from an architectural perspective.

Changes should preferably be made directly to the `Definition`:

``` csharp
camera.Definition.Zoom = 2f;
```

This keeps it clear that the `Definition` is the actual data source.

### Usage

Live should be used when the `Definition` itself can represent the
current state.

Typical examples include:

-   visual properties,
-   colors,
-   camera settings,
-   tool settings,
-   sizes,
-   parameters,
-   directly editable configuration.

### Live Rule

> The `Definition` is the current data source for the engine object.
>
> An additional get-only property on the engine object is optional.
>
> Live should be preferred over Applied as long as no independent engine
> object state is required.

------------------------------------------------------------------------

## 3. Applied

Applied is used when a definition value only describes an initial or
configuration state and the engine object subsequently owns a state that
is independent from it.

The transfer takes place inside:

``` csharp
ConfigureFromDefinition()
```

Example:

``` csharp
protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _body.SetTransform(
        Definition.StartPosition,
        Definition.StartRotation);
}
```

The data flow is:

``` text
Definition
    │
    │ ConfigureFromDefinition()
    ▼
Engine Object State
```

Afterwards, the two states are deliberately separated:

``` text
Definition State        Engine Object State
       │                         │
       └────── separated ────────┘
```

The engine object then works with its own state.

For that value, the `Definition` must not simultaneously be interpreted
as the current state of the engine object.

### Applied Rule

> Applied is used when the engine object requires an independent state.
>
> State is transferred from the `Definition` through
> `ConfigureFromDefinition()`.
>
> Afterwards, the engine object works with its own state until
> configuration is applied again.

------------------------------------------------------------------------

## 4. Example: Character with Physics

A character may, for example, have a start position:

``` csharp
Definition.StartPosition
```

This describes only the position where the character should begin.

When configuring the engine object, the start position is applied to a
physics body:

``` csharp
protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _body.SetTransform(
        Definition.StartPosition,
        Definition.StartRotation);
}
```

Afterwards, a system such as Box2D controls movement:

``` text
CharacterDefinition.StartPosition
              │
              │ ConfigureFromDefinition()
              ▼
          Box2D Body
              │
              ▼
      Physics Simulation
```

The current position now belongs to the state of the engine object or
its physics body.

`Definition.StartPosition`, in contrast, remains the configured start
position.

Therefore, the following implementation would be incorrect:

``` csharp
public Vector2 Position => Definition.StartPosition;
```

The current position must instead be read from the actual state of the
physics body.

Applied is necessary in this case because the current position evolves
independently from the original start position.

------------------------------------------------------------------------

## 5. Live vs. Applied

Live is the preferred architecture.

Applied deliberately creates an additional state that is separate from
the `Definition`. Therefore, Applied should not be used when the same
goal can be achieved with Live.

### Not Recommended

If `Zoom` does not require an independent state, the following
implementation is unnecessary:

``` csharp
private float _zoom;

protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _zoom = Definition.Zoom;
}

public float Zoom => _zoom;
```

This unnecessarily creates two states:

``` text
Definition.Zoom
      │
      ▼
    _zoom
```

### Preferred

Direct access:

``` csharp
camera.Definition.Zoom
```

or optionally as a get-only convenience property:

``` csharp
public float Zoom => Definition.Zoom;
```

### Decision Rule

``` text
                Definition Property
                        │
                        ▼
          Does the engine object need
           its own independent state?
                  │             │
                 No            Yes
                  │             │
                  ▼             ▼
                LIVE         APPLIED
                  │             │
            use directly       │
                                ▼
                    ConfigureFromDefinition()
                                │
                                ▼
                      Engine Object State
```

In short:

> **Live:** The `Definition` is the current data source.
>
> **Applied:** The `Definition` configures an independent state of the
> engine object.

------------------------------------------------------------------------

## 6. ConfigureFromDefinition and the Engine Lifecycle

`ConfigureFromDefinition()` is part of the general lifecycle of an
engine object.

The method may be executed in connection with the following operations:

-   `Load()`
-   `LoadAsync()`
-   `Reload()`
-   `ReloadAsync()`

``` text
Load / LoadAsync
Reload / ReloadAsync
        │
        ▼
ConfigureFromDefinition()
        │
        ▼
   Engine Object
```

Calling `ConfigureFromDefinition()` does not mean that every property
uses Applied.

### With Live

A Live value normally does not need to be processed inside
`ConfigureFromDefinition()`:

``` csharp
public float Zoom => Definition.Zoom;
```

If `ConfigureFromDefinition()` is nevertheless executed by the engine
lifecycle, no additional action is required for `Zoom`.

### With Applied

Applied values are applied to the engine object's independent state
inside `ConfigureFromDefinition()`:

``` csharp
protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _body.SetTransform(
        Definition.StartPosition,
        Definition.StartRotation);
}
```

A later `Reload()` or `ReloadAsync()` can therefore apply the current
values from the `Definition` to the engine object again.

------------------------------------------------------------------------

## 7. Editor and Inspector

The distinction between Live and Applied does not need to be stored as
an additional mode or metadata on the engine object.

An editor or inspector may generally call `Reload()` after changing a
`Definition`.

``` text
Inspector
    │
    │ Change Definition
    ▼
Definition
    │
    ▼
Reload()
    │
    ▼
ConfigureFromDefinition()
```

### Live

The change is already effective immediately through the `Definition`.

The additional reload is not necessary for that Live value, but it does
not create an architectural problem.

### Applied

The reload causes the changed definition value to be applied again to
the engine object's state through `ConfigureFromDefinition()`.

Therefore, the inspector does not need to know whether an individual
property uses Live or Applied.

``` text
Inspector changes Property
          │
          ▼
        Reload
          │
     ┌────┴────┐
     │         │
    Live    Applied
     │         │
     │         ▼
     │    Apply value again
     │
     ▼
No additional
action required
```

------------------------------------------------------------------------

## 8. Comparison with MVVM

The Sasogine principle is not MVVM, but it follows a comparable
architectural idea: data and its use are clearly separated.

Simplified:

  MVVM        Sasogine
  ----------- ----------------------------------------------
  Model       `Definition`
  ViewModel   Engine Object
  View        Presentation / Rendering
  Binding     Use of the `Definition` by the engine object

This comparison is only intended to provide a conceptual reference.
Sasogine does not implement MVVM.

MVVM typically describes a data flow such as:

``` text
Model
  │
  ▼
ViewModel
  │
  ▼
View
```

Sasogine focuses on:

``` text
Definition
    │
    ▼
Engine Object
```

There are exactly two ways to use definition data:

``` text
                    Definition
                        │
              ┌─────────┴─────────┐
              │                   │
              ▼                   ▼
             LIVE               APPLIED
              │                   │
              ▼                   ▼
        Direct Access    ConfigureFromDefinition()
                                  │
                                  ▼
                          Engine Object State
```

The key difference is:

**MVVM** primarily describes the separation and communication between
Model, ViewModel, and View.

**Sasogine** defines the boundary between a `Definition` and an engine
object and specifies how definition data is used by the engine object.

------------------------------------------------------------------------

## 9. Architecture Summary

For a new definition-based state, only a few questions are necessary:

1.  Can the `Definition` itself be the current data source?
2.  If yes: **use Live.**
3.  Does the engine object's state need to evolve independently from the
    `Definition`?
4.  Only then: **use Applied and configure the state through
    `ConfigureFromDefinition()`.**

The fundamental principle is:

> **Prefer Live.**
>
> **Use Applied only when an independent engine object state is actually
> required.**
>
> **With Applied, state is transferred from the `Definition` through
> `ConfigureFromDefinition()`.**

## Mandatory separation of definitions and serialization

This rule applies to every Sachssoft C# project, including games, applications, libraries, tools, examples, tests and templates, regardless of Sasogine dependency.

- Keep definitions in `Definitions/` and persistence implementations in a separate `Serialization/` directory and corresponding namespace. Follow the established Variety Golf architecture.
- Definitions contain properties, defaults, private property storage and only explicitly approved system methods. Inline normalization of own property values is allowed, for example `Math.Clamp`. Custom validation methods, helper methods and runtime logic are prohibited, regardless of visibility. They must not implement format-specific reading, writing, loading, saving, migration, file or stream access, or depend on serialization types or format-specific attributes.
- Definition architecture violations are errors. Deviations from the Definitions directory or namespace and member declaration order are warnings. Do not remove, suppress or weaken the definition analyzer to obtain a successful build.
- Serialization owns format mapping, readers, writers, persistence and compatibility migrations. Dependencies point from serialization to definitions, never in reverse. Partial classes, extension placement or forwarding methods must not circumvent this boundary.
- Keep inspectors, runtime logic and rendering separate from persistence. Reuse existing AOT-compatible serialization infrastructure without unnecessary abstractions.
- Before editing a definition or serializer, inspect the existing architecture and relevant callers. Preserve serialized contracts, defaults, existing assets, backward compatibility and runtime behavior. Test round trips and legacy loading.
- Treat violations as blocking architecture defects. Do not introduce new violations or extend existing ones. Correct affected legacy code in a dedicated refactoring task before adding further features to that subsystem. Do not silently reorganize unrelated projects.

## Mandatory technology selection for Sasogine-based projects

Before implementing a subsystem, inspect the current Sasogine source, its public API, relevant examples and the project's existing callers. Use Variety Golf as a reference for shader and serialization organization, not as a reason to copy incompatible rendering code. The following mappings are mandatory where applicable.

| Responsibility | Existing technology and project placement |
| --- | --- |
| Serialization | Sasodoc `SerializationBase<T>`, `FormatReaderBase` and `FormatWriterBase` in `Serialization/`. Keep definitions independent. Select XML, JSON or binary formatters at the persistence boundary, not in individual mapping classes. |
| Custom shaders | `Sachssoft.Engine.Graphics.Rendering.ShaderBase` in `Graphics/Shaders/`. Keep HLSL sources in `assets/shaders/`. |
| Rendering | Existing engine rendering APIs and game-specific renderers in `Graphics/Rendering/`. Use `ControlDrawContext` and its native batch for controls. |
| Resources | Existing `ResourceSourceBase`, `AssemblyResource` and applicable resource loaders. Preserve resource ownership and lifetime. |
| Texture atlases | `KeyedFrameSet` for named atlas frames and `GetTexture(frame)` for the correct atlas page. Use `TextureRegionRegistry` for named UI skin regions, not as a replacement for gameplay atlases. |
| UI | Native Sasogine Controls and skin infrastructure. Do not introduce Myra or a parallel control framework. |
| Styled properties | Existing style-property source generation with C# partial properties and `StylePropertyAttribute` for editor metadata. Do not hand-edit generated files. |
| Scenes | `IScene` and the existing `ISceneManager` lifecycle. Do not duplicate scene management. |

### Shader and rendering requirements

- Keep effect parameters in typed shader classes derived from `ShaderBase`. Store state in properties, bind it in `Apply()`, implement `Clone()` correctly and respect effect ownership and disposal.
- Compile .fx sources with the compatible MGFXC toolchain or Sasogine Shader Generator. For supported backends use `gl/*_gl.mgfxo`, `dx/*_dx.mgfxo`, `dx12/*_dx12.mgfxo` and `vk/*_vk.mgfxo`. Select the matching backend at runtime. Do not require unsupported backends or claim validation without testing.
- Keep gameplay-specific effects in the game, not the engine. Renderers own draw orchestration and graphics state, shaders own effect parameters, gameplay owns simulation state.
- Verify that the actual rendering path supports the effect. `ShaderBase` alone does not provide custom effect support in `ControlDrawContext` or `ControlFrameBatch`. Respect batching, clipping, transforms, alpha mode and resource lifetime. Do not begin/end a context-owned batch or mutate device state inside a custom control contrary to its contract.
- If an existing supported integration is insufficient, report the exact missing capability and obtain explicit approval before modifying Sasogine or introducing a parallel rendering path.

### Mandatory texture alpha and filtering standard

This rule applies to every Sachssoft project, including games, editors, native controls, icons, sprites, tiles and texture atlases. Projects without Sasogine must follow the equivalent alpha contract of their renderer.

- Premultiplied alpha is the default for shared runtime textures and native rendering. The alpha representation of the texture must match the blend state of every drawing path that consumes it.
- Treat ordinary RGBA PNG files as straight-alpha source assets. Check whether the loader or content pipeline already premultiplies them before converting. When a straight-alpha texture is loaded for premultiplied rendering, use the existing `Sachssoft.Engine.Graphics.Texture2DExtensions.ToPremultiplyAlpha()` or an existing loader that performs the same conversion. Convert exactly once, during asset preparation, never during drawing. Dispose of the temporary source texture when the conversion returns an independent owned texture.
- Use the existing native `Image.AlphaMode` and `TextureAlphaMode.Premultiplied` for premultiplied textures in Controls. Use `TextureAlphaMode.Straight` only for intentionally straight-alpha sources. For non-control rendering, keep the supported blend configuration consistent with the texture, such as `RenderOptions.Default` for premultiplied data or `RenderOptions.SceneStraightAlpha` for explicitly straight-alpha data.
- Prefer one correctly prepared shared texture for the game, map renderer and editor palette instead of separate conversions or incompatible drawing paths. Preserve original source PNGs, alpha values, intended tint colors and opacity. Do not premultiply already processed textures again.
- Preserve atlas frame boundaries and sufficient duplicated filtering gutters where linear sampling is used. Do not hide alpha errors by changing the artwork, forcing nearest-neighbor filtering, adding outlines or introducing a custom shader. Distinguish alpha mismatch from actual atlas bleeding or artwork defects.
- When investigating or validating transparency, inspect partially transparent edge pixels and the actual loader and blend state. Check previews and in-world drawing on light and dark backgrounds, at native size and non-integer zoom, including tinted and translucent variants where applicable. Report checks that could not be performed.

### Implementation gate

- Identify the applicable API, source path, reference implementation and ownership boundary before editing.
- Reuse existing AOT-compatible infrastructure. No speculative interfaces, duplicate serializers, resource managers or rendering frameworks.
- When the documented mapping conflicts with the actual API, report the discrepancy and correct the documentation before relying on it. Do not invent APIs.
- Keep project-specific rules and engine boundaries intact. Validate the affected behavior and report any untested backend or build.

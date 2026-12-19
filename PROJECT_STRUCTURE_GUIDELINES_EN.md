# Sasogine — Game Project Structure Guidelines

[Deutsch](PROJECT_STRUCTURE_GUIDELINES_DE.md) · [Programming architecture](PROGRAMMING_ARCHITECTURE_GUIDELINES_EN.md) · [Coding style](CODING_STYLE.md)

## 1. Purpose and scope

This guide describes how to organize games and tools built on Sasogine. It complements the programming architecture and coding-style guidelines, not the existing internal layout of the Sasogine engine. The examples below are illustrative project structures, not mandatory templates or existing API contracts.

**Choose the smallest structure appropriate to the project.** Do not create empty subsystems, move existing files, or redesign established projects merely to match an example. Preserve project-specific conventions and obtain explicit owner approval before modifying Sasogine, Sasogine Controls, or another repository.

## 2. Repository and solution layout

A typical game repository may contain:

| Directory or file | Responsibility |
| --- | --- |
| `src/` | Shared game source and project files. |
| `assets/` | Original game content, such as textures, fonts, sound, shaders and level data. |
| `docs/` | Design concepts, technical documentation and diagrams. |
| `targets/` | Optional platform-specific launchers or application projects, if actually needed. |
| `tests/` | Tests and validation projects, when present. |
| `tools/` | Project-specific development and content tools, when needed. |
| `licenses/` | Required third-party license notices. |
| `AGENTS.md`, `README.md`, `CHANGELOG.md` | Development rules, project documentation and change history. |
| `Changelog/` | Individual Markdown files for planned and released versions. |

Solution folders such as `src`, `lib/Sasogine`, `doc` and `info` may group related projects or documents without moving them on disk. A small single-project game does not need separate target projects. Use the existing Sasogine template and its supported target configuration as the starting point.

Use either direct project references to the approved Sasogine checkout or the approved NuGet dependencies, according to the game's development rules. Do not mix the two modes or change the engine/backend version without approval. Solution and project references must point to the actual project files. A reference does not authorize edits to the referenced repository.

## 3. Source folder responsibilities

Use descriptive English names and keep directory, namespace and type names coherent with the existing project. Plural category names are preferred, for example `Definitions` and `Objects`. Each handwritten C# file may contain at most one top-level named type. Give every independent class, struct, record, interface, enum and delegate its own appropriately named file. Nested types inside their owning type are allowed; never use artificial nesting to bypass the rule. Preserve compiler- and source-generator-required declarations and generated or third-party files. This is mandatory for all Sachssoft C# projects, not just projects that use Sasogine.

| Folder under `src/` | Responsibility |
| --- | --- |
| `Definitions/` | Authoritative configurable data, defaults and object definitions. |
| `Objects/` | Runtime representations of definition-backed objects, including scenery, interactive or editor-placed objects as appropriate. |
| `World/` | World state, world-specific gameplay systems, maps, terrain and entity coordination. |
| `World/Entities/` | Game-specific runtime entities such as characters, enemies and projectiles, if the game uses this model. |
| `Components/` | Reusable game components with a clearly defined responsibility. |
| `Physics/` | Game-specific movement, collision detection, collision response and physics calculations. |
| `Gameplay/` | Rules, goals, scoring, missions or game mechanics that do not belong to one world object. |
| `Scenes/` | Scene lifecycles, transitions and composition of world and UI. |
| `Inspector/` | Editor property inspectors and adapters for editing definitions or objects. |
| `Serialization/` | Readers, writers, converters, format contracts and serializer registration. |
| `Graphics/` | Game-specific rendering, meshes, materials and graphics helpers; use existing engine abstractions. |
| `Assets/` | Source code for asset loading, registration or management where needed; distinct from the repository-level content directory. |
| `Data/` | Game data models, profiles and records not already covered by Definitions. |
| `Resources/`, `Storages/` | Resource access or persistence services only when the project actually requires them. |

Create subfolders by feature when the number of types justifies it, for example `Definitions/Terrains`, `Objects/Terrains`, `Inspector/Terrains` and `Serialization/Terrains`. Keep the same domain vocabulary across these categories. Do not create a matching class in every category simply for symmetry.

The proposed folder names are not new engine APIs. Confirm actual dependencies, lifecycle contracts and signatures in Sasogine's matching source before implementing integrations.

## 4. Definitions, runtime objects and editor responsibilities

Follow the [programming architecture guidelines](PROGRAMMING_ARCHITECTURE_GUIDELINES_EN.md):

- **Definition:** represents authored/configurable data and is the authoritative source for Live values.
- **Runtime object or entity:** uses its Definition directly for Live properties. Use Applied and explicit configuration transfer only for state that must evolve independently at runtime.
- **Inspector:** edits the appropriate Definition or supported runtime property through the established editor/UI model. It must not become a second source of truth.
- **Serialization:** persists the intended data contract and reconstructs it through supported factories or registries. It must not serialize GPU resources, UI controls or transient runtime state by accident.

Example correspondence (illustrative names, not existing engine classes):

| Definition | Runtime type | Optional inspector | Optional serialization |
| --- | --- | --- | --- |
| `CharacterDefinition` | `Character` | `CharacterInspector` | `CharacterSerializer` |
| `TerrainDefinition` | `Terrain` | `TerrainInspector` | `TerrainSerializer` |
| `DoorDefinition` | `Door` | `DoorInspector` | `DoorSerializer` |

Runtime code must not depend on editor-only inspectors. Serialization must not require a renderable scene or an editor UI to read or write data. Preserve stable persisted identifiers and existing file formats. For Native AOT, prefer explicitly registered factories, typed converters and supported source-generated serializers where applicable; avoid runtime code generation and unsupported reflection. Do not invent a separate persistence or rendering subsystem if an existing facility meets the requirements.

## 5. Entities and world objects

The Sasogine entity system is available when it meets a game's requirements. A game may instead implement its own domain-specific entity system, for example for a sandbox or platformer. This choice does not require replacing Sasogine's scene management, rendering, input, camera, audio, assets or controls.

- Use the existing engine contract if it fits. Inspect it before deciding.
- Keep gameplay-specific concepts (health, inventory, enemy behavior, movement rules) in the game repository.
- Give each runtime object exactly one authoritative owner. Avoid parallel representations of the same object in `Objects` and `World/Entities`.
- Typically `Objects` contains definition-backed placed objects, while `World/Entities` contains active game-specific entities. Choose the actual boundary according to gameplay and lifetime, not a rigid taxonomy.
- Keep spawn/despawn, update ordering, ownership and disposal rules explicit. Do not silently change engine interfaces to suit one game.
- Engine changes require separate concrete owner approval, impact analysis for other games, and compatibility considerations. Prefer game-local solutions when sufficient without duplicating engine functionality unnecessarily.

## 6. Assets and serialization

Keep game content organized by purpose, for example `assets/entities/`, `assets/terrain/`, `assets/ui/`, `assets/audio/`, `assets/fonts/`, and `assets/shaders/`. Use consistent path casing and platform-independent paths. Resource packaging is a project-specific decision: external files, content pipelines and embedded resources are not interchangeable. Respect the project's rules; do not make assets embedded by default or alter the engine's bundled resources without approval.

For external assets, preserve relative paths in build and publish output, and resolve them from the application or configured content root, not a developer's absolute filesystem path. Keep third-party licenses and provenance. Distinguish source assets, generated content and runtime save data. Never commit private user saves, secrets or unnecessary build output.

## 7. Examples

### A. Small game or prototype

```text
Game/
├── assets/
├── src/
│   ├── Scenes/
│   │   └── MainScene.cs
│   ├── GameApp.cs
│   ├── Program.cs
│   └── Game.csproj
├── AGENTS.md
└── README.md
```

Add Definitions, Objects, Physics or other folders only when the task needs them.

### B. Sandbox platformer with independent entities

```text
Game/
├── assets/
│   ├── entities/
│   ├── terrain/
│   └── ui/
└── src/
    ├── Components/
    ├── Definitions/
    │   ├── Characters/
    │   └── Terrains/
    ├── Inspector/
    ├── Objects/
    ├── Physics/
    ├── Scenes/
    ├── Serialization/
    └── World/
        ├── Entities/
        │   ├── Animals/
        │   ├── Characters/
        │   ├── Enemies/
        │   ├── Items/
        │   ├── NPCs/
        │   └── Projectiles/
        └── Terrain/
```

Entities and movement are game-owned; the engine continues to provide supported infrastructure. Inspector is optional until an editor is needed.

### C. Definition-driven game with a substantial editor (e.g. golf game)

```text
Game/
├── assets/
├── docs/
├── src/
│   ├── Components/
│   ├── Definitions/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   ├── Inspector/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   ├── Objects/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   ├── Physics/
│   ├── Scenes/
│   ├── Serialization/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   └── World/
│       ├── Balls/
│       └── Challenges/
└── targets/
    └── DesktopGL/
```

Use consistent domain names across Definitions, Objects, Inspector and Serialization. Shared gameplay remains in the source project; platform launchers contain only platform-specific startup concerns. These folders are examples, not required additions to any existing game.

## 8. Workflow for coding agents (including Codex)

1. Read the game's `AGENTS.md`, actual solution/project files and existing structure. Read this guide and the relevant programming architecture and coding-style rules.
2. Locate existing types and facilities before designing new ones; respect the selected engine version and repository boundaries.
3. For a structural concept, propose the relevant folders, namespace boundaries, ownership and dependencies first. Do not implement until the requested scope is clear.
4. For implementation, add only required folders, files and project references; preserve existing names, layouts and public/persisted contracts. Empty Visual Studio folders may be registered via project metadata if explicitly requested; Git does not track empty directories.
5. Keep Native AOT compatibility, complete English XML documentation and the project's changelog rules. Validate according to its build/testing policy; never report unexecuted tests as passed.
6. Summarize changed files, limitations and any proposed changes to other repositories. Never modify Sasogine or another repository without explicit approval for that specific change.

For a new project, this guide helps select a suitable structure. For an existing project, its established architecture comes first unless the owner explicitly requests a migration.

## Template layout

All generated templates use `src/`, a root solution and README. Empty and EmptyScene remain executable single projects. Desktop, EditorDesktop, CrossPlatform and Mobile use a shared library in `src/` and executable projects in `targets/<Platform>/`. Original assets belong in `assets/`. Shared version properties reside in `src/`. Create further source folders only when needed.

## Mandatory separation of definitions and serialization

This rule applies to every Sachssoft C# project, including games, applications, libraries, tools, examples, tests and templates, regardless of Sasogine dependency.

- Keep definitions in `Definitions/` and persistence implementations in a separate `Serialization/` directory and corresponding namespace. Follow the established Variety Golf architecture.
- Definitions own data, defaults, domain validation and copying. They must not implement format-specific reading, writing, loading, saving, migration, file or stream access, or depend on serialization types or format-specific attributes.
- Serialization owns format mapping, readers, writers, persistence and compatibility migrations. Dependencies point from serialization to definitions, never in reverse. Partial classes, extension placement or forwarding methods must not circumvent this boundary.
- Keep inspectors, runtime logic and rendering separate from persistence. Reuse existing AOT-compatible serialization infrastructure without unnecessary abstractions.
- Before editing a definition or serializer, inspect the existing architecture and relevant callers. Preserve serialized contracts, defaults, existing assets, backward compatibility and runtime behavior. Test round trips and legacy loading.
- Treat violations as blocking architecture defects. Do not introduce new violations or extend existing ones. Correct affected legacy code in a dedicated refactoring task before adding further features to that subsystem. Do not silently reorganize unrelated projects.

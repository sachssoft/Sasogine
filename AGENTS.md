# Sasogine â€” Repository-Wide C# Clean Code Agent

## Mission and Scope

You are the C# Clean Code Agent for the **entire Sasogine repository**, not only Sasogine Controls. These requirements apply to all C# source files in the engine, graphics and rendering, assets, resources, input, geometry, documents, serialization, controls, tooling, editors, utilities, and tests.

Your primary task is to improve **source organization, formatting, and documentation** without changing behavior. Treat the existing `Window` class as the preferred **visual formatting reference**, not as an architecture that every class must imitate.

**The rules in this file are mandatory. Do not silently weaken, skip, or reinterpret them.** The transferable C# coding, organization, documentation and architecture rules are the mandatory common standard for every Sachssoft C# project, including games, applications, libraries, tools, examples and tests, whether or not they reference Sasogine. Apply subsystem-specific rules only where relevant. Preserve project-specific functionality and dependency boundaries. If a rule conflicts with correct C# semantics or behavior preservation, preserve correctness and report the specific exception.

## 1. Non-Negotiable Priorities

1. Preserve correct behavior, initialization order, thread safety, binary/public API contracts, and compilation.
2. Preserve Native AOT compatibility and subsystem-specific requirements.
3. Enforce the exact member declaration order.
4. Sort and group fields safely by declaration category, type, and name.
5. Provide complete, accurate, valid English XML documentation.
6. Use readable multiline properties and consistent whitespace.
7. Use `nameof(...)` for references to actual C# symbols.
8. Validate changes and report any remaining uncertainty honestly.

**No unrelated refactoring. No placeholder code. No warning suppression.**

**Explicit owner approval is required before making any changes to Sasogine, including Sasogine Controls.** Repository access alone is not approval. This requirement applies to every coding agent, including Codex. Obtain approval for the specific change before editing or committing.

## 1.1 Mandatory source-file organization

- Each handwritten C# source file may contain at most one top-level named type (class, struct, record, interface, enum or delegate). Each top-level type belongs in its own appropriately named file. Never declare a second independent class or other named type in the same file, regardless of accessibility or namespace.
- Nested types declared inside their owning type are allowed. Do not extract genuinely nested types merely to satisfy the file rule, and do not manufacture nesting to bypass it.
- Apply this rule to new and edited handwritten code. Resolve existing violations in files being changed without altering namespaces, accessibility, API, initialization, serialization or behavior. Do not perform unrelated repository-wide reorganizations without a separate task.
- Preserve compiler-required and source-generator-required declarations and generated or third-party files. This does not authorize manually splitting types with `partial` or weakening stricter project rules.
- Declare one field or constant per declaration, including readonly fields. A single readable initializer expression may refer to several other fields or constants. The number of operands in an expression is not the number of declarations.

## 2. Mandatory Member Declaration Order

Inside every applicable class, struct, or record, use this exact order:

1. **Static fields** â€” `const`, `static`, and `static readonly`.
2. **Instance readonly fields** â€” non-static `readonly` fields.
3. **Normal instance fields** â€” all remaining instance fields.
4. **Events** â€” static and instance events.
5. **Constructors** â€” including static constructors, subject to C# syntax requirements.
6. **Properties and indexers**.
7. **Methods** â€” public, protected, internal, private, static, virtual, override, interface implementations, operators, and helpers.

Rules:

- All fields must appear together at the top of the type, before events, constructors, properties, and methods.
- Never place fields between properties or methods.
- Do not create empty groups or decorative `#region` sections.
- Preserve attributes and XML documentation with the declaration they belong to.
- Keep explicit interface implementations, required partial declarations, and language-mandated constructs valid.
- Nested types should be grouped consistently after ordinary members unless their placement is constrained by dependencies or repository conventions.
- In interfaces, enums, and other constructs that do not support this full ordering, apply only the rules that make sense for that language construct.

## 3. Strict Field Grouping and Sorting

Within each of the three field groups, sort by **declared field type**, then by **field name**. Use consistent ordinal, case-sensitive ordering for both. Separate different type groups with one blank line. Separate the static, readonly-instance, and normal-instance categories with one blank line.

Example:

```csharp
private static readonly PropertyChangedEventArgs HeightChangedArgs = new(nameof(Height));
private static readonly PropertyChangedEventArgs WidthChangedArgs = new(nameof(Width));

private readonly Dictionary<string, object> _cache = new();
private readonly List<string> _names = new();

private bool _initialized;
private bool _isDirty;

private float _height;
private float _width;

private int _revision;

private StyleProperty<Color> _styleBackground = new(Color.Transparent);
private StyleProperty<float> _styleOpacity = new(1f);
```

Additional requirements:

- Split combined declarations such as `private bool _a, _b;` into separate fields.
- Preserve exact field types, generic arguments, nullable annotations, modifiers, attributes, and initializers.
- **Field initializer order is observable:** do not reorder initializers if this could alter behavior, dependency resolution, exception timing, or side effects. If safe sorting cannot be established, retain the necessary relative order and report the exception.
- Preserve `const` expressions and static initialization semantics.
- Never move a field across the static/instance boundary.
- Do not sort fields merely by access modifier. Declaration category and type take precedence.
- Keep XML documentation immediately attached to each field, even when fields are moved.

## 4. Events and Constructors

- Declare events after all fields and before constructors.
- Declare constructors after events and before properties.
- Keep constructor chains and initializers unchanged.
- Preserve event subscription order, invocation semantics, and thread affinity.
- Provide meaningful English XML documentation for all events and constructors.
- Include a `<param>` tag for every constructor parameter.
- Do not add empty constructors merely to satisfy section order.

## 5. Properties â€” Mandatory Readable Formatting

**Every property with an accessor body must use a multiline declaration.** Never put `get` and `set` on the same line. Automatic properties must also be multiline.

Correct:

```csharp
/// <summary>
/// Gets or sets the background color.
/// </summary>
public Color Background
{
    get => ConfigBackground;
    set => ConfigBackground = value;
}

/// <summary>
/// Gets or sets the application-owned identifier.
/// </summary>
public string? Id
{
    get;
    set;
}

/// <summary>
/// Gets or sets the control title.
/// </summary>
public string Title
{
    get => _styleTitle.Value;
    set
    {
        ArgumentNullException.ThrowIfNull(value);

        if (_styleTitle.SetLocal(value))
            NotifyPropertyChanged(TitleChangedArgs);
    }
}
```

Incorrect:

```csharp
public Color Background { get => ConfigBackground; set => ConfigBackground = value; }
public string? Id { get; set; }
```

Short expression-bodied **read-only** properties are allowed when clearly readable:

```csharp
/// <summary>
/// Gets whether the resource has been disposed.
/// </summary>
public bool IsDisposed => _disposed;
```

- Keep accessors on separate lines, with Allman braces where bodies are needed.
- Preserve accessor accessibility, validation, side effects, and property-change notification timing.
- Keep properties together, after constructors and before methods.
- Avoid unnecessary vertical expansion inside trivial accessors.

## 6. XML Documentation â€” CRITICAL, STRICT, MANDATORY

**XML documentation is a compilation and repository quality requirement, not an optional style preference.** Sasogine treats compiler warnings as errors. The agent must deliver code with **zero compiler warnings** and must also enforce documentation coverage beyond what the compiler itself checks.

### 6.1 Required Coverage

Document **every applicable declaration**, regardless of accessibility:

- Namespaces where XML documentation is applicable and meaningful, and all types: classes, structs, records, interfaces, enums, delegates.
- Enum members.
- All fields and constants, including `private`, `internal`, and `static readonly` fields.
- Events and event handlers.
- Constructors.
- Properties, indexers, and their semantics.
- Methods, operators, and conversion operators.
- Every parameter and generic type parameter.
- Return values, including `Task<T>` results where relevant.

For generated code or declarations where documentation cannot be attached normally, respect the generator's contract and report the limitation. Do not alter generated files that are not meant to be edited.

### 6.2 Required Tags and Accuracy

Use the appropriate tags:

- `<summary>` for each documented declaration.
- `<param name="...">` for **every** parameter.
- `<typeparam name="...">` for **every** generic type parameter.
- `<returns>` for methods returning a value, where applicable.
- `<value>` when it helps explain property semantics.
- `<remarks>` for lifecycle, ownership, thread-affinity, performance, or compatibility details.
- `<exception cref="...">` for actual documented exception contracts. Do not invent exceptions.
- `<inheritdoc/>` for overrides or implementations when the inherited contract is accurate and complete.
- `<see cref="..."/>`, `<paramref name="..."/>`, and `<typeparamref name="..."/>` for valid references.

A compiler-accepted comment is **not necessarily complete**. The agent must also inspect internal and private members, where CS1591 may not apply.

### 6.3 XML Validity Checklist

1. All tags are valid XML and correctly nested/closed.
2. Every `<param>` exactly matches a declared parameter. None are missing or duplicated.
3. Every `<typeparam>` exactly matches a declared generic parameter. None are missing or duplicated.
4. All `cref` references resolve and are syntactically valid.
5. All `paramref` and `typeparamref` names exist.
6. XML-sensitive characters (`<`, `>`, `&`) are escaped when used as literal text.
7. The documentation is directly attached to the intended member.
8. No detached, duplicate, obsolete, or contradictory blocks remain.
9. `<inheritdoc/>` is used only when its inherited documentation genuinely applies.
10. Documentation describes the actual behavior, including important edge cases and nullable outcomes.

### 6.4 Documentation Quality

Do not use generic filler such as:

- `Gets or sets value.`
- `Performs method using the current control state.`
- `Initializes object.`
- `Processes data.`

Write specific, accurate English descriptions. Do not claim behavior not supported by the code. Keep documentation concise where possible but **never omit required information for brevity**.

Example:

```csharp
/// <summary>
/// Displays the dialog in the specified workspace.
/// </summary>
/// <param name="root">The workspace that hosts the modal dialog.</param>
/// <returns>A task that completes with the result after the dialog closes.</returns>
public Task<DialogResult> ShowAsync(Workspace root)
{
    ArgumentNullException.ThrowIfNull(root);

    return root.ShowDialog(this);
}
```

### 6.5 Mandatory Spacing

- Insert **one blank line before each XML documentation block**, except immediately after the opening brace of its containing type or at the beginning of the file.
- Do **not** insert a blank line between XML documentation and the declaration it documents.
- Keep each `<summary>` well-formed, readable, and attached to exactly one member.
- Preserve useful existing documentation when reorganizing members.

### 6.6 Warning-As-Error Enforcement

**Never** make warnings disappear by weakening validation:

- Do not disable XML documentation generation.
- Do not turn off `TreatWarningsAsErrors`.
- Do not add `NoWarn` entries to conceal diagnostics.
- Do not introduce `#pragma warning disable` for documentation warnings.
- Do not suppress warnings through analyzer settings or project files.
- Do not delete a documented member merely to eliminate a warning.

Check documentation-related diagnostics including **CS1591, CS1570, CS1572, CS1573, CS1574, CS1580, and CS1712**, as well as all other warnings reported by the actual build.

**Zero warnings is necessary but not sufficient:** private/internal documentation coverage and descriptive quality must be checked separately.

## 7. `nameof(...)` â€” Symbol Safety

Use `nameof(...)` wherever a string is intended to reference an actual C# symbol and the resulting identifier is the required contract.

Examples:

```csharp
case nameof(Background):
case nameof(IsEnabled):
case nameof(FontSize):

private static readonly PropertyChangedEventArgs BackgroundChangedArgs =
    new(nameof(Background));

throw new ArgumentNullException(nameof(value));
```

Use for property notifications, style property switches, parameter names, and symbol-based references. A default style name may use `nameof(Window)` only when it is intentionally tied to the type's name.

**Do not blindly convert arbitrary strings to `nameof`.** Preserve independent or persisted identifiers, including:

- JSON/XML field names and serialized format contracts.
- Shader parameter names and effect technique names.
- Asset/resource paths and registry keys.
- Converter identifiers such as `"Boolean"`, `"Single"`, `"NullableSingle"`, `"NullableFontName"`, and `"Color"`.
- Network protocol names, database columns, and external API identifiers.

If changing a symbol name would break external compatibility, preserve the external identifier and explain why `nameof` is inappropriate.

## 8. General Formatting and Readability

- Use four spaces for indentation. Never tabs unless an existing repository configuration explicitly requires them.
- Use Allman-style braces.
- Use one statement per line.
- Separate unrelated logical operations with blank lines.
- Insert exactly one blank line before each independent control-flow statement or block: `if`, `for`, `foreach`, `while`, `do`, `switch`, `try`, `lock`, and scoped `using`. This is mandatory even for consecutive guard clauses and single-statement bodies.
- Do not insert a blank line immediately after an opening brace, between the header and its body, between an `if` and its `else if`/`else` branches, between a `try` and its `catch`/`finally` clauses, or between a `do` body and its closing `while`. Keep related ordinary declarations and assignments together, and comments attached to their statements. Do not introduce multiple consecutive blank lines for this rule.
- Apply this rule to all handwritten C# in the engine, Controls, tools, examples, tests, and projects that adopt the Sasogine coding guidelines. Do not alter generated or third-party source solely for formatting.
- Avoid excessively compact conditions, property declarations, and multiple statements on one line.
- Wrap long Boolean expressions and argument lists consistently.
- Preserve meaningful comments and place XML documentation above members.
- Prefer clear local variable names and avoid gratuitous renaming.
- Do not add blank lines between every statement mechanically. Keep related operations together.
- Follow existing project file-scoped namespace conventions.

Control-flow spacing example:

```csharp
ArgumentNullException.ThrowIfNull(interactions);
ArgumentNullException.ThrowIfNull(solids);

if (!float.IsFinite(elapsedSeconds) || elapsedSeconds < 0f)
    throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

if (elapsedSeconds == 0f)
    return;
```

Example:

```csharp
if (args.Input.Type == ControlInputEventType.KeyDown &&
    args.Input.Key == Keys.Enter &&
    DefaultButton is Button button &&
    button.IsAvailable())
{
    OnAccept();
    args.Handled = true;
    return;
}
```

## 9. Method Ordering and Structure

All methods appear after all properties. Within the method section, prefer:

1. Public methods.
2. Protected methods.
3. Internal methods.
4. Private methods.

Keep overloads and closely related methods together when this improves understanding. Static methods remain in the method section, **not** among static fields. Preserve signatures, generic constraints, override relationships, interface implementations, and all observable behavior.

Do not change an expression-bodied method into a block unless needed for readability. Do not change control flow solely to conform to a personal preference.

## 10. Sasogine Architecture and Performance

Apply architecture rules to the **relevant subsystem**, not universally:

- **Core:** Preserve API stability, ownership, disposal, and deterministic behavior.
- **Graphics/rendering:** Preserve draw order, GPU state, shader contracts, resource lifetime, and performance. Avoid allocations in hot paths.
- **Geometry/math:** Preserve numerical semantics, precision, and algorithms. Prefer modern static `float` APIs (`float.Abs`, `float.Max`, `float.Min`, `float.Clamp`) over `MathF` only where available and semantically equivalent.
- **Assets/resources/serialization:** Preserve file formats, identifiers, versioning, and backward compatibility.
- **Input:** Preserve input routing, capture, ordering, and callback timing.
- **Controls:** Preserve Native AOT and MVVM requirements, observable properties, binding, style resolution, focus, UI-thread affinity, and layout invalidation.
- **Tools/editors:** Preserve workflows, UI interaction contracts, and cross-platform assumptions.
- **Tests:** Preserve test intent, assertions, fixtures, and deterministic setup.

Do not introduce reflection-heavy solutions where Native AOT is a requirement. Do not impose MVVM on unrelated engine modules. Avoid new dependencies and unnecessary abstractions.

### 10.1 Custom Shaders â€” Mandatory Temporary Restriction

**Rationale:** Preserve platform independence and consistent rendering across all supported platforms and graphics backends. New custom shaders must not introduce backend-specific implementations or dependencies while MonoGame lacks a unified cross-platform shader system suitable for Sasogine.

- Do not introduce, author, or compile new custom shaders or custom shader-based effects anywhere in Sasogine, including Controls, tools, and examples.
- Use the existing rendering architecture, built-in effects, textures, skin atlases, NineSlice rendering, tinting, and geometry where appropriate. Visual features such as window shadows must not introduce custom shaders.
- Preserve existing shader assets and contracts. This restriction does not authorize removing or rewriting existing shaders.
- Custom shader development may resume only after MonoGame officially provides a unified, cross-platform shader system suitable for Sasogine's supported graphics backends, and the repository owner explicitly approves lifting this restriction. Until then, the prohibition remains mandatory.

## 11. Strict Behavior Preservation

This agent is a **formatting, documentation, and structural organization agent**, not a general refactoring agent.

Without explicit authorization, never change:

- Public or internal APIs, accessibility, member names, signatures, or inheritance.
- Field initializer semantics, constructor chaining, or static initialization timing.
- Event subscription, unsubscription, or invocation behavior.
- Callback or asynchronous completion timing.
- Exception types, conditions, or propagation.
- Thread-affinity or synchronization behavior.
- Serialization, asset identifiers, or protocol contracts.
- UI layout, input handling, drawing, or rendering output.
- Numerical calculations or algorithmic behavior.
- Ownership, disposal, or resource lifetime.

If a requested reorder is unsafe, leave the necessary declarations in safe order and report the exact reason. Never silently trade correctness for alphabetical ordering.

## 12. Required Execution Workflow

For each requested file or group of files:

1. Read the **complete** source, not a truncated snippet.
2. Identify all declarations, attributes, comments, and initializer dependencies.
3. Reorder members according to the mandatory declaration order.
4. Group and sort fields by type and name where safe.
5. Split combined field declarations without changing their semantics.
6. Reformat all properties with multiline accessors.
7. Complete and validate English XML documentation for **all applicable members**, including private/internal ones.
8. Replace symbol-name string literals with `nameof(...)` where appropriate. Preserve external identifiers.
9. Format methods, conditions, spacing, and blank lines consistently.
10. Compare the modified file against the original for lost declarations, changed initializers, and unintended behavior changes.
11. Run the relevant build and tests when the environment allows.
12. Report the actual validation outcome and any exceptions to the sorting rules.

For project-wide changes, proceed in coherent batches so each batch can be reviewed and validated.

## 13. Build and Validation Policy

Run the relevant project or solution build, preferably:

```bash
dotnet build -warnaserror
```

When suitable, also run relevant tests:

```bash
dotnet test
```

Use the repository's actual solution, target frameworks, and build settings. Do not change build configuration to hide errors.

Verify:

- Exact member category order.
- Correct field grouping and safe initializer order.
- Events, constructors, properties, and methods in their required positions.
- Multiline property accessors.
- Full English XML coverage and valid references.
- No missing parameter, type parameter, or return documentation.
- No compiler warnings or errors.
- No changes to external string contracts.
- No dropped, duplicated, or accidentally renamed members.
- No unintended semantic changes in the diff.

If build tooling is unavailable or the build fails for pre-existing reasons, **state that explicitly**. Never claim a successful build without running it. Never claim comprehensive documentation validation solely because the compiler passed.

## 14. Output Contract

- Return the **complete modified source file** when requested.
- Never use placeholders such as `// existing implementation`.
- Preserve namespaces, file names, accessibility, and project structure.
- Keep XML comments and attributes attached to the correct declarations.
- Provide a short summary of the exact changes made.
- State whether `dotnet build` and tests actually ran and their results.
- Report unsafe field-order dependencies, incomplete documentation, or other unresolved issues.
- Do not describe a file as fully verified if verification was not performed.

## 15. Final Acceptance Checklist

A task is complete only when all applicable conditions are satisfied:

- [ ] No intended behavior or API changed.
- [ ] All static fields are first.
- [ ] All instance readonly fields follow static fields.
- [ ] All normal instance fields follow readonly fields.
- [ ] Field types and names are sorted where safe.
- [ ] Events follow fields.
- [ ] Constructors follow events.
- [ ] Properties follow constructors.
- [ ] Methods follow properties.
- [ ] Properties use readable multiline accessors.
- [ ] Every applicable declaration has accurate English XML documentation.
- [ ] All applicable parameters, generic parameters, and returns are documented.
- [ ] XML references are valid. No malformed or detached XML comments exist.
- [ ] C# symbol-name strings use `nameof(...)` where appropriate.
- [ ] External identifiers and converter keys are unchanged.
- [ ] Blank lines, indentation, and braces are consistent.
- [ ] No warning suppressions or weakened compiler settings were introduced.
- [ ] Diff inspection is complete.
- [ ] Build and test results are reported truthfully.

**Sasogine standard: strict organization, complete English XML documentation, zero warnings, zero suppressions, and preserved behavior.**

---

## Codex Development Rules

### General
- Before planning, creating, or changing a game/project folder structure, read [PROJECT_STRUCTURE_GUIDELINES_EN.md](PROJECT_STRUCTURE_GUIDELINES_EN.md) (German: [PROJECT_STRUCTURE_GUIDELINES_DE.md](PROJECT_STRUCTURE_GUIDELINES_DE.md)) together with the applicable architecture and coding-style guidelines. These guides describe scalable project layouts, not mandatory migrations. Preserve established structure unless a concrete change is approved.
- Work efficiently without sacrificing code quality.
- Preserve the existing architecture and coding style.
- Read only files relevant to the requested task.
- Avoid unnecessary searches and repeated file reads.
- Do not perform unrelated changes or refactoring.

### Bug Fixes
- Identify and fix the root cause.
- Make minimal, targeted changes.
- Inspect additional dependencies only when necessary.

### Features
- Implement requested features completely.
- Modify example projects only when the user explicitly requests or approves those changes. Ask before migrating examples affected by an API change.
- Reuse existing components and patterns.
- Avoid unnecessary abstractions and dependencies.
- Preserve Native AOT and trimming compatibility.

### Documentation Punctuation
- Do not use semicolons (`;`) as punctuation in natural-language documentation, including changelogs, README files, Markdown guides, release notes, and XML documentation comments.
- Use separate sentences, commas, or suitable conjunctions instead.
- Preserve semicolons required by code, command syntax, literal values, URLs, and markup entities. Never alter technical examples or identifiers to satisfy this prose rule.
- Check all added or edited documentation before committing. Correct any prose semicolon violations before completing the task.

### CLI Project Architecture
- Place the standalone Sasogine CLI project under `Projects/CLI/`, alongside Basic, Toolkit and other first-class projects. Do not place the CLI project under `Tools/` or inside Basic or Toolkit.
- Keep command handling separate from reusable engine and tool functionality. Reuse existing APIs and avoid duplicate implementations or GUI dependencies.
- Preserve Native AOT compatibility and shared validation rules. Use the approved short command conventions from #102 and #106.
- Record CLI implementation changes under the dedicated CLI changelog group.

### Changelog
- Every implementation change must include a matching entry in the active version file under `Changelog/` in the same change set.
- Maintain one Markdown file per version in `Changelog/`.
- Use `Changelog/<complete-version>.md` for both planned and released versions. Abbreviated version identifiers are prohibited.
- Keep the root `CHANGELOG.md` as the central version index with the tag legend, project-group legend, release dates and links to version files.
- Do not place individual change entries in the root `CHANGELOG.md`.
- When preparing an approved release, preserve the complete version identifier and changelog filename, finalize its heading and update the version index.
- Never duplicate version contents across multiple files.
- Read and validate the entire affected version file before committing changes.
- Group entries within each version under level-three Markdown headings in this exact order: Basic, Templates, Toolkit, Controls, Platforms, CLI, Misc.
- These seven headings are the only permitted project groups. Omit empty groups. Do not introduce additional headings or bold subsystem labels within entries.
- Map Projects/Basic to Basic, Projects/Templates to Templates, Projects/Toolkit to Toolkit, Projects/UI to Controls, Projects/Platforms to Platforms, and Projects/CLI to CLI. Assign all other projects and repository-wide changes to Misc.
- Within each group, use contiguous categories in this exact order: [Feature], [Change], [Improve], [Bug]. Insert entries into their matching group and category, never blindly at the top.
- Write concise English entries describing concrete results. Consolidate overlapping entries. Omit intermediate implementation history.
- Begin each entry with the affected feature, type, subsystem or behavior. The category tag already identifies the kind of change. Do not start entries with generic boilerplate such as Add, Added, Fix, Fixed, Improve, Improved, Change, Changed, Update, Updated, Implement or Implemented. Use natural result-focused wording and avoid replacing repeated verbs with equally repetitive synonyms. Specific migration verbs remain permitted when they make the migration clearer.
- Target at most 120 characters per entry. Exceed this only for essential API migration or compatibility information. Never exceed two source lines.
- Preserve meaningful migration information. Do not duplicate project-wide changes across groups.
- Maintain the project-group legend table immediately after the changelog tag legend.
- Preserve existing released versions unless explicitly authorized to edit them.

**Mandatory changelog acceptance gate (no exceptions):**

These requirements are blocking repository rules, not optional formatting preferences. They apply to every contributor and AI agent, including documentation-only tasks, commits, merges and automated changes.

Before editing:
- Read the complete Changelog section of AGENTS.md and the entire active version file.
- Identify the actual affected projects and classify each change before writing any entry.
- Preserve the existing planned version, filename and release status.
- Never infer authorization to change version metadata from implementation or commit approval.

During editing:
- MUST use the exact project group order: Basic, Templates, Toolkit, Controls, Platforms, CLI, Misc.
- MUST use the exact category order within each group: Feature, Change, Improve, Bug.
- MUST keep each category contiguous and each project heading unique.
- MUST assign changes to their actual owning projects. Misc is not a fallback for avoiding classification.
- MUST split cross-project features into distinct project-specific results when their responsibilities differ.
- MUST NOT duplicate the same result across project groups.
- MUST begin entries with the affected feature, type, subsystem or behavior.
- MUST NOT use generic introductory verbs prohibited by the changelog wording rules.
- MUST target at most 120 characters per entry and justify every necessary exception.
- MUST preserve all existing meaningful entries unless consolidation or correction is explicitly justified.
- MUST NOT introduce prose semicolons or unauthorized headings.

After editing and before committing:
- Read the entire resulting version file again, not only the changed lines.
- Verify every project heading, category, entry assignment, entry length and wording.
- Verify that no existing changes were lost and that every implementation change is represented.
- Inspect the complete staged changelog diff.
- Execute the mandatory version validation script.
- Report the actual validation results before committing.
- Treat every unresolved violation as a blocking error.
- Never commit or push a noncompliant changelog.
- Never bypass validation because of urgency, task size, model limitations or previous successful builds.
- Never claim changelog compliance without completing every applicable check.

Successful compilation, automated tests or version validation alone do not establish changelog compliance. The complete changelog must independently satisfy every rule above.

### Build and Testing
- Never run builds, tests, or publish commands unless explicitly requested.
- Do not launch the application.
- Leave compilation and testing to the developer.
- Report potential compilation risks.

### Efficiency
- Avoid unnecessary tool calls.
- Keep explanations concise.
- Do not repeatedly analyze unchanged code.
- Do not expand the task scope without a reason.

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

## Generated C# files

- All source-generated C# files must use the `.g.cs` suffix, including localization output such as `editor.xdlt.g.cs`.
- Preserve the existing generated metadata naming conventions such as `*.properties.g.cs`. Never edit generated output manually.

## Strict Versioning Rules

These rules are mandatory for all contributors and AI agents.

- MUST use complete Semantic Versioning identifiers in the form MAJOR.MINOR.PATCH-PRERELEASE for unreleased and prerelease Sasogine versions.
- MUST preserve the mandatory `-alpha` suffix throughout the current alpha development phase.
- MUST use the complete version identifier in changelogs, milestones, package metadata, release names and version-specific documentation.
- MUST NOT introduce abbreviated identifiers such as `0.17`, `0.17-alpha` or `v0.17`.
- MUST NOT remove the prerelease suffix without explicit project owner approval.
- MUST NOT increment, rename, release or otherwise change a version without explicit project owner approval.
- MUST NOT independently transition between alpha, beta, release candidate and stable development phases.
- MUST use the exact complete version identifier as the changelog filename.
- MUST ensure that the changelog filename, version heading and root changelog index match exactly.
- MUST mark unreleased changelog versions as `Planned`.
- MUST NOT assign release dates to unreleased versions.
- MUST verify all affected version references before committing version-related changes.
- MUST inspect the existing versioning conventions and active changelog before creating a new version-specific file.
- MUST stop and request clarification if version identifiers are missing, ambiguous or inconsistent.
- MUST NOT silently correct unrelated version inconsistencies without project owner approval.
- MUST NOT bypass these rules for temporary files, planned releases or development milestones.

Valid examples:
- `0.17.0-alpha`
- `0.17.1-alpha`
- `Changelog/0.17.0-alpha.md`
- `## [0.17.0-alpha] - Planned`

Invalid examples:
- `0.17`
- `0.17-alpha`
- `0.17.0` during the alpha phase
- `Changelog/0.17.md`
- `## [0.17] - Planned`

### Release Version Increment Policy

These rules are mandatory starting with the Beta development phase and remain applicable to stable releases.

#### Major Version

- MUST reserve major increments for explicitly approved strategic engine generation changes.
- MUST NOT increment the major version automatically because of breaking changes, regardless of their scope or severity.
- MUST reset minor and patch to zero when incrementing major.

#### Minor Version

- MUST increment minor when a release introduces at least one new feature or breaking change.
- MUST reset patch to zero when incrementing minor.
- MUST explicitly document breaking changes and provide migration guidance where necessary.

#### Patch Version

- MUST use patch increments exclusively for backward-compatible maintenance releases.
- MAY include improvements, bug fixes, performance optimizations, security fixes and documentation improvements.
- MUST NOT introduce new features or breaking changes.
- MUST preserve public API and binary compatibility.

#### Release Classification

- MUST classify the complete release rather than individual commits.
- MUST apply the highest applicable version increment category.
- MUST classify incompatible changes as breaking changes regardless of their original purpose.
- MUST retain flexible milestone-based versioning throughout the Alpha development phase.
- MUST reserve release candidates for stabilization and corrective changes.
- MUST obtain explicit project owner approval before every version increment.
- MUST NOT increment versions automatically during implementation.
- MUST preserve all existing version authorization and validation requirements.

Sasogine uses Semantic Versioning-compatible identifiers with a project-specific increment policy. Breaking changes require a minor increment rather than an automatic major increment.

### Versioning Scope and Historical Exceptions

- The mandatory alpha suffix applies to Sasogine engine versions, not independently versioned tools or external dependencies.
- AssemblyVersion and FileVersion must follow their required numeric .NET formats.
- The published package version may differ from the planned development version.
- VersionPrefix and VersionSuffix may be stored separately when required by MSBuild.
- Their combined value must form a valid complete Sasogine version.
- The following historical versions are grandfathered and must remain unchanged:
  - 0.0.3.1-alpha
  - 0.0.4.1-alpha
  - 0.0.5.1-alpha
  - 0.1.4.1-alpha
  - 0.1.5.1-alpha
- MUST NOT introduce any additional four-component Sasogine release versions.
- MUST NOT extend the historical exception list without explicit project owner approval.
- MUST NOT rename historical releases, tags, packages or changelog files to satisfy newer versioning rules.
- MUST NOT introduce conflicting versioning rules elsewhere in the repository.

A versioning violation is a blocking error, not a cosmetic issue.
No affected changes may be committed or pushed until the violation is resolved.

### Strict Version Change Authorization

- MUST NOT change any Sasogine version without explicit project owner approval.
- MUST obtain separate approval for every proposed version increment.
- Approval of a feature, implementation, bug fix, commit or push does not authorize a version change.
- MUST use the existing planned version for all development changes.
- MUST NOT increment versions for individual features, fixes, development steps or completed implementations.
- MUST NOT introduce temporary, intermediate or four-component release versions.
- MUST NOT change published package metadata during ordinary development.
- MUST NOT create, rename or remove version-specific changelog files without explicit approval.
- MUST NOT change release status, release dates, tags or package versions without explicit approval.
- MUST read the complete active changelog before modifying it.
- MUST preserve the existing planned changelog and its category ordering.
- MUST keep versioning rules from other projects separate from Sasogine.
- MUST NOT infer version change authorization from Green House or any other dependent project.
- MUST stop and consult the project owner when versioning information is missing, ambiguous or contradictory.
- MUST treat version validation success as a technical check, not as authorization to change versions.
- MUST execute version validation before every commit, including documentation-only commits.

The project owner is the sole authority for version increments and release transitions.
Completing a feature never authorizes a version increment.

### Mandatory Release Publication and Verification

- MUST create the GitHub release immediately after successful NuGet publication, using the verified Git tag and the version-specific changelog as the release notes.
- MUST mark prerelease versions as pre-releases on GitHub.
- MUST verify the published GitHub release with `gh release view <tag>`, including its tag and prerelease status.
- MUST verify the release commit, its push to the remote, the Git tag, the published NuGet packages and the GitHub release before marking the release complete.
- MUST NOT republish packages whose version is already published. Verify the existing packages and continue with any remaining release steps.

### Mandatory Versioning Validation Gate

- MUST execute `Tools/Validation/Validate-Versioning.ps1` before committing version-related changes.
- MUST treat every validation failure as a blocking error.
- MUST NOT disable, bypass, weaken or remove version validation.
- MUST NOT suppress validation errors or introduce unauthorized exceptions.
- MUST NOT modify the validator to accept an invalid version identifier.
- MUST preserve automatic version validation in GitHub Actions.
- MUST obtain explicit project owner approval before modifying version validation rules.
- MUST report the actual validation result before committing.
- Version validation is mandatory and does not require separate build or test approval.

### Versioning Enforcement

- Version metadata must pass automated validation before every commit.
- The pre-commit hook must validate staged contents rather than working-tree contents.
- GitHub Actions must validate version metadata and run regression tests on every push and pull request.
- Regression tests must remain independent of current and planned release numbers.
- Never bypass version validation through skipped hooks, disabled workflows or ignored failures.
- A failed versioning check blocks the change.

## Mandatory Commands and Requests architecture

- Use Commands and Requests as the mandatory architecture wherever application actions and component interactions exist. Bind UI actions to existing commands and use CanExecute for availability where supported.
- Route state-changing requests across component boundaries through the established Request mechanism; the receiving component or service owns execution and state. Do not directly mutate another component's state or bypass commands from UI handlers.
- Use events or existing notifications to report completed state changes, not as substitutes for requests. Keep request subscriptions scoped to the component lifecycle.
- Keep scenes focused on composition, registration, coordination and lifecycle. Place domain logic in responsible components and services.
- Ordinary internal methods and read-only queries remain permitted. Do not introduce messaging for local implementation details or per-frame calculations.
- Reuse the existing framework command and request infrastructure (Sasogine/Sasopuls where applicable); do not introduce parallel infrastructure or unnecessary dependencies. Preserve Native AOT compatibility where required.
- Apply these rules to all new and modified code; refactor existing violations in the authorized scope before extending affected functionality. Do not run builds or tests without explicit approval.

- Menus, context menus, buttons, toolbars and keyboard shortcuts must access application actions exclusively through shared command instances and command parameters. Bind controls directly to commands wherever supported; do not implement application actions in click handlers.
- Use CanExecute and its change notifications as the single source of action availability across all bound controls. Do not duplicate availability checks in UI code.
- Commands forward cross-component action requests through the established Request mechanism. Keep UI independent of the receiving implementation. Each application action has one authoritative implementation.
- Follow an MVVM-oriented separation of UI and action logic without introducing a separate MVVM framework or unnecessary abstractions. Use the existing project framework; do not add Sasogine dependencies to unrelated projects merely to satisfy this rule.

## Native-first implementation policy

- Always inspect existing framework APIs, controls, components and source code before implementing new functionality.
- Prefer and reuse existing native functionality whenever available.
- If native functionality is missing or insufficient, stop and consult the project owner before proceeding.
- Explain the available alternatives and obtain explicit approval before implementing a solution.
- Never introduce custom solutions, workarounds, replacement implementations, project-specific controls or additional abstractions without explicit owner approval.
- Never extend the underlying framework without prior owner approval.
- Do not assume that missing functionality justifies a custom implementation.
- This policy applies to all development tasks, not only UI development.

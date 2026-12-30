# Definition architecture analyzer

The analyzer runs in the existing Roslyn analyzer assembly. It does not generate runtime code or add a runtime dependency.

## Definition recognition

A class, struct or interface is recognized through the actual `Sachssoft.Engine.IDefinition` symbol, an inherited definition, a name ending in `Definition` or `DefinitionBase`, or the actual `DefinitionMemberAttribute` on a member. Moving a recognized type to another directory or namespace does not disable semantic enforcement. Partial declarations and generated source are analyzed.

## Definition members

Definitions hold properties and default values. Private non-delegate storage, constructors used to initialize data, and property accessors are allowed. Public fields, events, nested types, operators, finalizers, static constructors, own methods, local functions and anonymous functions are rejected. Compiler-synthesized members are not considered handwritten members.

Approved methods are actual implementations of the following existing system contracts, including implementations that override the same method:

- `IDefinitionCloneable.Clone()`
- `IDefinitionResettable.Reset()`
- `IDefinitionSettingsCopyable.CopySettingsFrom(IDefinition)`
- `IDefinitionMetadata.GetProperty(string)` and `GetProperties()`
- `ICustomPropertyProvider.GetOrCreateCustomProperties()` (existing lazy property storage contract)
- Actual `System.Object` overrides of `Equals`, `GetHashCode` and `ToString`

A method with the same name but without the actual contract is not permitted. This initial implementation preserves the existing custom-property storage contract pending final owner review of permitted system methods. A definition must not introduce custom validation methods. Inline normalization of own property values, such as `Math.Clamp`, is allowed without a general list of permitted .NET calculation methods.

## Diagnostics

| ID | Severity | Purpose |
| --- | --- | --- |
| SASDEF001 | Error | Prohibited definition member |
| SASDEF002 | Warning | Definition outside the recommended directory or namespace |
| SASDEF003 | Warning | Incorrect member declaration order |
| SASDEF004 | Error | Direct dependency on serialization, XML/JSON, file access or recognized runtime services |
| SASDEF005 | Error | Local or anonymous function hidden in a definition |
| SASDEF006 | Error | Suppression attribute targeting a mandatory definition diagnostic |

The diagnostic descriptors are not configurable. Structural diagnostics remain warnings, even when warnings are treated as errors. Roslyn can still mark a non-configurable analyzer diagnostic as suppressed when a `SuppressMessage` attribute is present. `DefinitionSuppressionGuardGenerator` detects source attributes targeting SASDEF001, SASDEF004, SASDEF005 or SASDEF006, including `UnconditionalSuppressMessage`, assembly-level suppressions and constant diagnostic identifiers. It emits SASDEF006 at the attribute location and generates a C# `#error` (CS1029) so that suppressing the analyzer or generator diagnostic does not make the compilation pass. The independent test project verifies the compiler error itself, not just the generator diagnostic.

The guard examines the source available to the generator. It does not prevent removal of the analyzer/generator assembly, alteration of the build pipeline or suppression attributes emitted by another generator in the same pass. Protected build and CI verification remain required.

## Static analysis boundary

This first implementation is not a complete purity analysis. It does not prove that private fields are used exclusively for properties, that every constructor or accessor is free of side effects, or that arbitrary transitive method calls are free of runtime logic. It checks direct semantic references to known persistence namespaces and runtime contracts. A plain type with all definition-identifying signals removed cannot reliably be identified by static analysis alone. Additional checks and protected build/CI integration are required to prevent removal or replacement of the analyzer itself.

Existing definition architecture violations must be corrected without weakening diagnostics. The independent analyzer tests and application integration are separate next steps. No existing engine definition or consumer project is modified by this implementation.

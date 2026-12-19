# Sasogine CLI — Concept

## Goal

Provide a cross-platform, non-interactive command-line interface for PowerShell, terminals, CI/CD and AI-assisted development. Reuse existing Sasogine and Sasodoc capabilities rather than duplicating them.

## Project structure

`Tools/SasogineCLI/` contains the CLI entry point and command handling. Shared processing logic belongs in the appropriate existing subsystem or reusable tool component. The CLI must not depend on Avalonia.

## Proposed commands

| Command | Responsibility |
| --- | --- |
| `sasogine info` | Engine version and available modules |
| `sasogine new` | Project creation from templates |
| `sasogine api search <query>` | Discover engine APIs |
| `sasogine api describe <type>` | Display signatures, documentation and source locations |
| `sasogine shader compile <path>` | Compile shaders with compatible MGFXC |
| `sasogine shader validate <path>` | Validate shader sources and backend artifacts |
| `sasogine texture convert <path>` | Convert textures |
| `sasogine texture resize <path>` | Resize textures |
| `sasogine atlas validate <path>` | Validate atlas frames and pages |
| `sasogine skin validate <path>` | Validate skin resource references |
| `sasogine document convert <path>` | Convert supported Sasodoc formats |
| `sasogine project validate` | Validate project structure and applicable architecture rules |

## Command contract

- Support help, version information, explicit input/output paths and non-interactive execution.
- Provide human-readable output and `--format json` with a documented, versioned schema. Send diagnostics to stderr and keep machine-readable stdout clean.
- Use consistent exit codes for success, invalid arguments, validation failures and execution failures.
- Do not silently overwrite files. Require explicit overwrite permission and support dry runs for applicable mutations.
- Report unsupported capabilities and missing dependencies clearly.

## AI integration

API discovery should use version-matched source or generated metadata and XML documentation rather than runtime reflection that compromises Native AOT. Include fully qualified names, signatures, source locations and relevant architecture references where available. Do not invent missing APIs. Project validation should report rule identifiers and actionable diagnostics. The CLI does not require an AI service or network access for local operations.

## Shader integration

Reuse compatible MGFXC and the existing Shader Generator conventions for OpenGL, DirectX 11, DirectX 12 and Vulkan. Compile only requested and supported targets. Preserve backend-specific output naming and distinguish successful compilation from runtime rendering validation.

## Distribution

Target Windows and Linux, Native AOT-compatible standalone executables and global .NET tool distribution. Verify packaging and runtime compatibility independently. No graphical dependencies.

## Implementation phases

1. CLI entry point, help, info, JSON output and exit-code contract.
2. API discovery and shader compilation.
3. Texture processing and project validation.
4. Atlas, skin, Sasodoc conversion and template integration.
5. Packaging, documentation and cross-platform validation.

## Acceptance criteria

Commands work non-interactively in PowerShell and CI, return reliable exit codes, provide documented JSON, reuse existing functionality, preserve architecture boundaries and report unsupported operations. Verify Native AOT and each supported distribution target before release.

This is a planned concept. Command names and implementation details require verification against the existing tool APIs before implementation.

<p align="center">
  <img src="https://raw.githubusercontent.com/sachssoft/Sasogine/main/Assets/Logo/sasogine-logo.png" width="160" alt="Sasogine">
</p>

# Sasogine

[![NuGet](https://img.shields.io/nuget/vpre/Sachssoft.Sasogine?label=NuGet)](https://www.nuget.org/packages/Sachssoft.Sasogine)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512BD4)](https://dotnet.microsoft.com/)
[![MonoGame](https://img.shields.io/badge/MonoGame-3.8.7--preview.1-E73C00)](https://monogame.net/)
[![Native AOT](https://img.shields.io/badge/Native%20AOT-oriented-blue)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![Status](https://img.shields.io/badge/Status-Alpha-orange)](CHANGELOG.md)
[![License](https://img.shields.io/badge/License-View-lightgrey)](LICENSE.md)

**[English](README.md) | [Deutsch](README_DE.md)**

## Overview

Sasogine is a modular game engine framework written in C# and built on MonoGame. It provides reusable infrastructure for developing games, graphical applications, editors and interactive tools.

The framework focuses on performance, explicit architecture, platform independence, Native AOT compatibility and predictable resource management.

Sasogine extends MonoGame with its own application architecture, scene management, rendering infrastructure, asset management, user interface framework and development tools.

## Development status

| Component | Status |
|---|---|
| Package version | 0.16.0-alpha |
| Development version | 0.17.0-alpha |
| MonoGame dependency | 3.8.7-preview.1 |
| Target frameworks | .NET 8, .NET 9, .NET 10 |
| Release stage | Alpha |

Sasogine is under active development. APIs, file formats and platform integrations may change before the stable release.

See the [changelog](CHANGELOG.md) for released and planned changes.

## Key features

- Modular application and game architecture
- Scene and component management
- Extensible services and platform abstractions
- 2D rendering, geometry and shader integration
- Texture atlases and sprite resources
- Asset management and package infrastructure
- Keyboard, mouse, touch and gamepad input
- Audio playback and resource management
- Native user interface framework
- XML-based definitions and styling
- Typed properties and generated metadata
- Localization infrastructure
- Roslyn analyzers and source generators
- Native AOT and trimming-oriented development
- Desktop and mobile project templates

## Architecture

Sasogine separates reusable engine functionality from platform-specific services and graphics backends.

```mermaid
flowchart TD
    A[Games and Applications] --> B[Sasogine Controls]
    A --> C[Sasogine Toolkit]
    A --> D[Sasogine Documents]
    A --> E[Sasogine Core]
    B --> E
    C --> E
    D --> E
    E --> F[Platform Services]
    E --> G[Graphics Backends]
    G --> H[MonoGame]
```

| Module | Responsibility |
|---|---|
| Basic | Application lifecycle, scenes, components, rendering, input, audio and assets |
| Controls | Native UI framework, layouts, styling, input and rendering |
| Toolkit | Reusable tools and application functionality |
| Documents | Document and definition integration |
| Scripting | Scripting infrastructure |
| Platforms | Operating system and device integration |
| Backends | Graphics backend integration |
| Templates | Project creation and application structure |
| Analyzers | Compile-time analysis and generated metadata |

The architecture uses explicit service boundaries and favors reusable engine functionality over application-specific workarounds.

The current development version also establishes Commands and Requests as architectural conventions.

See the [architecture guidelines](PROGRAMMING_ARCHITECTURE_GUIDELINES_EN.md).

## Sasogine Controls

Sasogine Controls is an independent user interface framework within the engine. It renders directly through the game graphics infrastructure and does not require an external desktop UI framework.

It is designed for game interfaces, HUDs, menus, editors, inspectors and graphical tools.

### User interface features

- Buttons, labels, text input and selection controls
- Lists, trees, scrolling containers and menus
- Layout containers and workspace management
- Keyboard, mouse, touch and focus handling
- Custom controls and reusable control composition
- Styled properties and typed metadata
- Skins and reusable visual definitions
- Brush-based styling
- NinePatch rendering and texture atlases
- DPI-aware layout and scaling
- Batched UI rendering
- Compile-time metadata generation

The styling and metadata systems are designed to minimize runtime reflection and support Native AOT and trimming.

Explore the [Controls example](Examples/Intermediate.05.Controls/) and the [Editor example](Examples/Advanced.03.Editor/).

## Rendering

Sasogine provides reusable rendering infrastructure for games and graphical applications.

The rendering system includes sprite and shape batching, geometry, textures, shader integration and dedicated UI batching.

Sasogine Controls supports FrameBatch rendering with multi-texture batching on supported graphics paths.

Graphics capabilities depend on the selected backend and its MonoGame implementation.

## Platforms and graphics backends

| Platform | Graphics integration | Availability |
|---|---|---|
| Windows | DesktopGL / OpenGL | Existing backend |
| Windows | WindowsDX / DirectX 11 | Existing backend |
| Windows | WindowsDX12 / DirectX 12 | Preview backend |
| Windows | DesktopVK / Vulkan | Preview backend |
| Linux | DesktopGL / OpenGL | Existing backend |
| Linux | DesktopVK / Vulkan | Preview backend |
| macOS | DesktopGL / OpenGL | Existing backend |
| macOS | DesktopVK / Vulkan runtime | Preview integration |
| Android | MonoGame Android | Platform project |
| iOS | MonoGame iOS | Platform project |
| Web browsers | WebAssembly | Experimental support planned |
| Apple platforms | Metal | Planned |

The repository contains platform and backend implementations at different stages of development. Their presence does not imply complete feature parity or production readiness.

Mobile deployment requires the corresponding .NET workloads and platform SDKs.

## Native AOT and performance

Sasogine is developed with Native AOT and trimming in mind.

The engine favors typed metadata, compile-time generation, reusable buffers and predictable allocation behavior.

Performance measurements are maintained separately from implementation code so that results can be reproduced and evaluated under defined conditions.

### Controls benchmarks

The repository includes UI benchmarks comparing different rendering approaches and MonoGame UI libraries.

The benchmarks cover static interfaces, layout changes and dynamic control updates under JIT and Native AOT.

An archived benchmark from December 27, 2026 recorded the following recurring managed allocations for Sasogine FrameBatch in the dynamic workload:

| Buttons | JIT | Native AOT |
|---:|---:|---:|
| 100 | 0 B/frame | 64 B/frame |
| 1,000 | 0 B/frame | 64 B/frame |
| 5,000 | 0 B/frame | 288 B/frame |

These results describe a specific benchmark configuration and are not a general performance guarantee.

The investigation identified recurring allocations in MonoGame OpenGL buffer uploads involving Marshal.SizeOf under Native AOT.

- [Benchmark projects](Benchmarks/)
- [Archived benchmark results](Benchmarks/Controls.FrameBatch/Results/2026-12-27/)
- [Allocation investigation](https://github.com/sachssoft/Sasogine/issues/127)
- [Allocation optimization](https://github.com/sachssoft/Sasogine/issues/132)

Complete allocation-free execution across all backends remains a development goal.

## Getting started

Install the .NET SDK required by your project. Building the current repository requires a compatible .NET 10 SDK.

### Project templates

Install the Sasogine template package:

```sh
dotnet new install Sachssoft.Sasogine.Templates::0.16.0-alpha
dotnet new list sasogine
```

The template collection includes:

| Template | Purpose |
|---|---|
| CrossPlatform | Shared application with multiple platform targets |
| Desktop | Desktop games and applications |
| EditorDesktop | Desktop editors and graphical tools |
| Mobile | Android and iOS applications |
| Empty | Minimal application foundation |
| EmptyScene | Minimal scene-oriented foundation |

Use the template list to discover the available short names and configuration options.

### NuGet packages

For an existing project, select the engine modules and graphics backend required by your application.

```sh
dotnet add package Sachssoft.Sasogine --version 0.16.0-alpha
dotnet add package Sachssoft.Sasogine.Controls --version 0.16.0-alpha
```

A compatible platform and graphics backend must also be configured.

#### Core libraries

| Package | Description | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [C](https://www.nuget.org/packages/C) | o | [![NuGet](https://img.shields.io/nuget/vpre/C)](https://www.nuget.org/packages/C) | [![Downloads](https://img.shields.io/nuget/dt/C)](https://www.nuget.org/packages/C) |
| [B](https://www.nuget.org/packages/B) | a | [![NuGet](https://img.shields.io/nuget/vpre/B)](https://www.nuget.org/packages/B) | [![Downloads](https://img.shields.io/nuget/dt/B)](https://www.nuget.org/packages/B) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [U](https://www.nuget.org/packages/U) | s | [![NuGet](https://img.shields.io/nuget/vpre/U)](https://www.nuget.org/packages/U) | [![Downloads](https://img.shields.io/nuget/dt/U)](https://www.nuget.org/packages/U) |
| [B](https://www.nuget.org/packages/B) | e | [![NuGet](https://img.shields.io/nuget/vpre/B)](https://www.nuget.org/packages/B) | [![Downloads](https://img.shields.io/nuget/dt/B)](https://www.nuget.org/packages/B) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [R](https://www.nuget.org/packages/R) | e | [![NuGet](https://img.shields.io/nuget/vpre/R)](https://www.nuget.org/packages/R) | [![Downloads](https://img.shields.io/nuget/dt/R)](https://www.nuget.org/packages/R) |
| [W](https://www.nuget.org/packages/W) | i | [![NuGet](https://img.shields.io/nuget/vpre/W)](https://www.nuget.org/packages/W) | [![Downloads](https://img.shields.io/nuget/dt/W)](https://www.nuget.org/packages/W) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [D](https://www.nuget.org/packages/D) | o | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [D](https://www.nuget.org/packages/D) | o | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [S](https://www.nuget.org/packages/S) | k | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |

#### Graphics backends

| Package | Description | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [O](https://www.nuget.org/packages/O) | p | [![NuGet](https://img.shields.io/nuget/vpre/O)](https://www.nuget.org/packages/O) | [![Downloads](https://img.shields.io/nuget/dt/O)](https://www.nuget.org/packages/O) |
| [O](https://www.nuget.org/packages/O) | p | [![NuGet](https://img.shields.io/nuget/vpre/O)](https://www.nuget.org/packages/O) | [![Downloads](https://img.shields.io/nuget/dt/O)](https://www.nuget.org/packages/O) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [V](https://www.nuget.org/packages/V) | u | [![NuGet](https://img.shields.io/nuget/vpre/V)](https://www.nuget.org/packages/V) | [![Downloads](https://img.shields.io/nuget/dt/V)](https://www.nuget.org/packages/V) |
| [V](https://www.nuget.org/packages/V) | u | [![NuGet](https://img.shields.io/nuget/vpre/V)](https://www.nuget.org/packages/V) | [![Downloads](https://img.shields.io/nuget/dt/V)](https://www.nuget.org/packages/V) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [D](https://www.nuget.org/packages/D) | i | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [D](https://www.nuget.org/packages/D) | i | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [D](https://www.nuget.org/packages/D) | i | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [D](https://www.nuget.org/packages/D) | i | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |

#### Platform libraries

| Package | Description | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [W](https://www.nuget.org/packages/W) | i | [![NuGet](https://img.shields.io/nuget/vpre/W)](https://www.nuget.org/packages/W) | [![Downloads](https://img.shields.io/nuget/dt/W)](https://www.nuget.org/packages/W) |
| [W](https://www.nuget.org/packages/W) | i | [![NuGet](https://img.shields.io/nuget/vpre/W)](https://www.nuget.org/packages/W) | [![Downloads](https://img.shields.io/nuget/dt/W)](https://www.nuget.org/packages/W) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [L](https://www.nuget.org/packages/L) | i | [![NuGet](https://img.shields.io/nuget/vpre/L)](https://www.nuget.org/packages/L) | [![Downloads](https://img.shields.io/nuget/dt/L)](https://www.nuget.org/packages/L) |
| [L](https://www.nuget.org/packages/L) | i | [![NuGet](https://img.shields.io/nuget/vpre/L)](https://www.nuget.org/packages/L) | [![Downloads](https://img.shields.io/nuget/dt/L)](https://www.nuget.org/packages/L) |
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [m](https://www.nuget.org/packages/m) | a | [![NuGet](https://img.shields.io/nuget/vpre/m)](https://www.nuget.org/packages/m) | [![Downloads](https://img.shields.io/nuget/dt/m)](https://www.nuget.org/packages/m) |
| [m](https://www.nuget.org/packages/m) | a | [![NuGet](https://img.shields.io/nuget/vpre/m)](https://www.nuget.org/packages/m) | [![Downloads](https://img.shields.io/nuget/dt/m)](https://www.nuget.org/packages/m) |

#### Project templates

| Package | Description | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | a | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [.](https://www.nuget.org/packages/.) | N | [![NuGet](https://img.shields.io/nuget/vpre/.)](https://www.nuget.org/packages/.) | [![Downloads](https://img.shields.io/nuget/dt/.)](https://www.nuget.org/packages/.) |
| [.](https://www.nuget.org/packages/.) | N | [![NuGet](https://img.shields.io/nuget/vpre/.)](https://www.nuget.org/packages/.) | [![Downloads](https://img.shields.io/nuget/dt/.)](https://www.nuget.org/packages/.) |

Android and iOS platform projects are available in the repository but are not currently published as separate NuGet packages.

[View all published Sachssoft packages](https://www.nuget.org/profiles/tcs-1986).

## Development tools

| Tool | Purpose |
|---|---|
| [Shader Generator](Tools/SasogineShaderGenerator/) | Shader generation |
| [Texture Converter](Tools/SasogineTextureConverter/) | Texture preparation and conversion |
| [Image Resizer](Tools/SachssoftImageResizer/) | Image resizing |
| [SVG Converter](Tools/SachssoftSvgConverter/) | SVG conversion |
| [Roslyn Analyzers](Build/Sachssoft.Sasogine.Analyzers/) | Compile-time validation and source generation |

An integrated command-line toolchain is planned for future development.

## Examples

The repository contains examples organized by difficulty.

| Level | Topics |
|---|---|
| Beginner | Application setup, scenes, textures, shapes, text and audio |
| Intermediate | Components, assets, shaders, geometry, controls and joysticks |
| Advanced | Definition bindings, packages, editors, inspection and performance |

See the complete [example collection](examples.md).

## Repository structure

```text
Sasogine/
  Assets/       Shared resources and branding
  Benchmarks/   Performance measurements
  Build/        Analyzers and build infrastructure
  Changelog/    Version-specific changes
  Docs/         Technical documentation
  Examples/     Example applications
  Projects/     Engine modules and platform integrations
  Tests/        Automated tests
  Tools/        Development and validation tools
```

## Documentation

- [Changelog](CHANGELOG.md)
- [Architecture guidelines](PROGRAMMING_ARCHITECTURE_GUIDELINES_EN.md)
- [Coding style](CODING_STYLE.md)
- [Package build instructions](PackageBuildInstructions.md)
- [Custom properties](Docs/custom_properties.md)
- [Scripting](Docs/scripting.md)
- [Frame sets](Docs/frame_sets.md)
- [Tile drawing tool](Docs/tile_drawing_tool.md)
- [Backend concepts](Docs/backend_concepts.md)

## Roadmap

Future development focuses on:

- Continued Controls and rendering improvements
- Automated testing and regression validation
- Compile-time definition validation
- Extended localization and development tools
- Experimental WebAssembly support
- Shader pipeline improvements
- Additional graphics backend integration
- Memory safety and performance optimization
- Preparation for the Beta development stage

The roadmap is subject to change.

See the [milestones](https://github.com/sachssoft/Sasogine/milestones) and [issues](https://github.com/sachssoft/Sasogine/issues) for the current planning.

## Contributing

Contributions, reproducible bug reports and technical feedback are welcome.

Please read the [contribution guidelines](CONTRIBUTING.md) and [coding style](CODING_STYLE.md) before contributing.

## License

See [LICENSE.md](LICENSE.md) for licensing information.

Sasogine is developed by Tobias Sachs (Sachssoft).

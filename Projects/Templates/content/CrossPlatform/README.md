# SasogineTemplate

Shared game with separate DesktopGL, WindowsDX, Android and iOS targets.

Shared source is located in `src/`. Executable platform projects are located in `targets/`. Original content belongs in `assets/`.

Build the desired project using `dotnet build targets/DesktopGL/SasogineTemplate.DesktopGL.csproj`. Android and iOS require the corresponding .NET 10 workloads and iOS requires an Apple toolchain. Build individual targets when other workloads are unavailable.

# Sachssoft.Sasogine.Templates

Six project templates for Sasogine. The shown template names do not use the `(Sachssoft)` suffix.

| Template | Command | Backend choice |
|---|---|---|
| Sasogine Empty | `sasogine-empty` | DesktopGL, WindowsDX, WindowsDX12, DesktopVK |
| Sasogine Empty with Scene | `sasogine-scene` | DesktopGL, WindowsDX, WindowsDX12, DesktopVK |
| Sasogine Desktop | `sasogine-desktop` | DesktopGL, WindowsDX, WindowsDX12, DesktopVK |
| Sasogine Editor Desktop | `sasogine-editor` | DesktopGL, WindowsDX, WindowsDX12, DesktopVK |
| Sasogine Crossplatform | `sasogine-crossplatform` | DesktopGL, WindowsDX, Android, iOS |
| Sasogine Mobile | `sasogine-mobile` | OpenGL ES only (current Android/iOS support) |

- **Project name:** `-n` determines the project filename and assembly name.
- **Root Namespace:** optional textbox (`--RootNamespace`). When omitted, automatically uses the project name, converted to a valid C# namespace.
- **Sasogine Version:** `current` selects the engine version in `Sachssoft.Sasogine.Package.props` when the templates are packed. Use the template package that matches the engine release you target. The `0.14.1-alpha` option predates the platform services that these starters use.
- **Desktop graphics:** `--Backend` chooses a Sasogine NuGet backend for the single-target desktop templates, not just a runtime flag. `MonoGamePlatform` is set to `Windows` for WindowsDX and to the matching name for others.
- **Mobile:** Android and iOS are separate target projects. `DesktopVK` is not a substitute for an Android Vulkan package.

## Build and test locally (without uploading to NuGet.org)

Run the validation script from the repository root.

```powershell
pwsh -NoProfile -File Tools/Validation/Test-Templates.ps1
```

The script packs the templates and their Sasogine dependencies from the checkout. It installs the template package into an isolated .NET template hive and removes the hive, feed, generated projects and their restore cache on exit.

## Repository dependency

The packaging `.csproj` imports `..\..\Sachssoft.Sasogine.Package.props`, reads `VersionPrefix`, `VersionSuffix`, and `MonoGameVersion` and updates only staged copies of each `Sasogine.TemplateVersions.props`. Generated projects do **not** import files from the Sasogine source repository.

## Validation

The matrix covers Empty, Empty with Scene, Desktop, Editor Desktop, Crossplatform and Mobile. It uses .NET 8, 9 and 10 target frameworks, checks local package versions and an invalid backend choice, and publishes desktop launchers as a smoke test. The DesktopGL launcher publishes with Native AOT. The WindowsDX launcher uses a regular .NET publish because its MonoGame backend depends on WinForms and SharpDX. Use `-SkipPublish` on hosts without a Native AOT toolchain.

CI uses PowerShell 7 and the .NET SDK specified in `global.json` on Windows to build DesktopGL and WindowsDX configurations. Restore needs NuGet.org for external dependencies. Android builds require the Android workload, SDK and JDK. iOS builds require macOS, the iOS workload and Xcode. The script checks workload packs using the SDK that evaluates the target project and reports which platform builds it skips.

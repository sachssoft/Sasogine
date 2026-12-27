# Application settings and graphics timing

## Rendering

Set `GraphicsConfiguration.MaximumFrameRate` to a nonnegative FPS value. Zero leaves
the explicit limit disabled. Change `GameApplicationBase.MaximumFrameRate` and
`VSyncEnabled` on the application thread at runtime.

The frame gate skips not-yet-due drawing opportunities before calling the backend.
It does not set a fixed update interval or alter game time. On variable-step loops
it sleeps briefly after a rejected rendering opportunity to avoid a tight spin.
The MonoGame update and presentation loop remains shared: VSync, scheduling
precision, backend restrictions and fixed-step updates can reduce the attainable
rendering frequency or affect the observed update cadence. This is not a
real-time or separate-thread simulation scheduler.

## Settings

Basic owns `GameSettings` and `IGameSettingsSerializer`. It does not depend on
Sasodoc. Applications using Sasogine Documents can supply
`SasodocGameSettingsSerializer`, which defaults to JSON.

Configure the existing settings factory in `ConfigureApplication` with the
`Sachssoft.Engine.Services.Platform` and `Sachssoft.Engine.Documents.Serialization` namespaces:

```csharp
configuration.Settings = app => new GameSettings(
    app.GetService<IFileSystemService>() ?? new LocalFileSystemService(),
    new SasodocGameSettingsSerializer(),
    "GreenHouse");
```

Use the platform filesystem service when one is registered, particularly on mobile.
The default settings file is `settings.json` beneath the application data directory.
Alternatively provide a `LocalFileSource` for an explicit local file path.

```csharp
if (Settings is GameSettings settings)
{
    MaximumFrameRate = settings.GetValue("MaximumFrameRate", 60);
    VSyncEnabled = settings.GetValue("VSync", true);

    settings.SetValue("MaximumFrameRate", 120);
    settings.SetValue("VSync", false);
    settings.Save();
}
```

Application-owned settings are loaded by the existing content lifecycle and saved
on normal release. Explicit saves are supported. Missing files use caller-provided
defaults. Invalid documents are reported in `LastLoadError`. Defaults remain
available and the invalid file is backed up before a successful replacement.
Other I/O failures are not suppressed.

Supported persisted values are null, strings, booleans, integer types, floating
point types, decimals, characters, GUIDs, DateTime, TimeSpan, dictionaries with
string keys, and arrays of objects containing supported values. Enums are stored
as stable names and can be retrieved through the concrete typed getter. Arbitrary
CLR objects and typed value arrays require explicit conversion to supported
settings values. Custom serializers may choose a different format. Their
deserializers must report malformed data as InvalidDataException and must leave
streams open.

Temporary files are completed and flushed before same-filesystem replacement.
This protects the prior settings against unsuccessful serialization and most
interrupted writes. Filesystem-level guarantees depend on the platform and storage
provider. Directory metadata durability after power loss is not guaranteed.

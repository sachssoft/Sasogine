# Runtime logging

Sasogine logging belongs to the application, not a separate logging tool.
It is independent of the existing debug display and disabled by default.

Enable file logging before running the application by configuring its
`GameConfiguration.Diagnostics.Logger`, or configure it at the start of
`ConfigureApplication`:

```csharp
protected override void ConfigureApplication(ApplicationConfiguration configuration)
{
    string directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyGame");
    Diagnostics.Logger = new FileLogger(Path.Combine(directory, "game.log"), LogLevel.Info, append: true);
}
```

Use the `Sachssoft.Engine.Diagnostics` namespace. The file logger creates missing
directories, writes UTC timestamps and severity labels in UTF-8, and closes each
record immediately. Set `append: false` to replace the existing file on the first
accepted write. `MinimumLevel` can be changed at runtime.

Record errors handled by application code explicitly:

```csharp
catch (IOException error)
{
    Diagnostics.Log(LogLevel.Error, "Could not load the saved game.", error);
}
```

Sasogine also records errors from its own application lifecycle and asset
loading/reloading paths. Unhandled managed exceptions and unobserved task
exceptions are logged while the application is initialized and active.
Logging never changes exception propagation or task observation.
Native crashes, forced termination, and failures outside the application
lifetime cannot be guaranteed to leave a log record.

Implement `ILogger` to provide another destination. The diagnostics context owns
the configured logger and disposes it if disposable when replaced or when the
application is disposed. Use `Diagnostics.Log` and `Diagnostics.IsEnabled` to
coordinate access with logger replacement. File access failures are available
through `FileLogger.LastError`, and exceptions thrown by a custom logger are
available through `DiagnosticsContext.LastLoggingError`.

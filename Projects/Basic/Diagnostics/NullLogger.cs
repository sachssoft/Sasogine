using System;

namespace Sachssoft.Engine.Diagnostics;

/// <summary>Discards all diagnostic messages without performing output.</summary>
public sealed class NullLogger : ILogger
{
    /// <summary>Prevents creation of additional no-op loggers.</summary>
    private NullLogger()
    {
    }

    /// <summary>Gets the shared disabled logger.</summary>
    public static NullLogger Instance { get; } = new();

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel level) => false;

    /// <inheritdoc/>
    public void Log(LogLevel level, string message, Exception? exception = null)
    {
    }
}

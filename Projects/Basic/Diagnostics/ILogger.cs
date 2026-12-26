using System;

namespace Sachssoft.Engine.Diagnostics;

/// <summary>Receives application diagnostic messages independently of debug displays.</summary>
public interface ILogger
{
    /// <summary>Determines whether messages of the specified severity are accepted.</summary>
    /// <param name="level">The severity to check.</param>
    /// <returns>Whether the message would be accepted.</returns>
    bool IsEnabled(LogLevel level);

    /// <summary>Records a diagnostic message and optional exception.</summary>
    /// <param name="level">The severity of the message.</param>
    /// <param name="message">The diagnostic text.</param>
    /// <param name="exception">The optional exception including its diagnostic details.</param>
    void Log(LogLevel level, string message, Exception? exception = null);
}

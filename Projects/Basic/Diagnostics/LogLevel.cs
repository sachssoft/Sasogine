namespace Sachssoft.Engine.Diagnostics;

/// <summary>Defines the severity of a diagnostic message in increasing order.</summary>
public enum LogLevel
{
    /// <summary>Detailed diagnostic information for development.</summary>
    Debug,
    /// <summary>Normal application activity.</summary>
    Info,
    /// <summary>A potential problem that does not prevent continued operation.</summary>
    Warning,
    /// <summary>A failed operation or recoverable application error.</summary>
    Error,
    /// <summary>A severe failure that may terminate the application.</summary>
    Critical
}

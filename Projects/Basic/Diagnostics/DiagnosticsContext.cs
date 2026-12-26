using System;

namespace Sachssoft.Engine.Diagnostics;

/// <summary>Provides configuration and services used for runtime diagnostics.</summary>
/// <remarks>The context owns its configured logger and disposes it when replaced or when the context is disposed.</remarks>
public sealed class DiagnosticsContext : IDisposable
{
    /// <summary>Serializes logger access and lifetime changes.</summary>
    private readonly object _gate = new();

    /// <summary>Indicates that the context has been disposed.</summary>
    private bool _disposed;

    /// <summary>Stores the last exception thrown by a configured logger.</summary>
    private Exception? _lastLoggingError;

    /// <summary>Stores the currently owned logger.</summary>
    private ILogger _logger = NullLogger.Instance;

    /// <summary>Gets or sets the debug display used to present diagnostic information.</summary>
    public IDebugDisplay? DebugDisplay { get; set; }

    /// <summary>Gets or sets the diagnostic information to display.</summary>
    public DiagnosticsDisplayFlags Flags { get; set; } = DiagnosticsDisplayFlags.FPS;

    /// <summary>Gets or sets the owned logger. Logging is disabled by default.</summary>
    /// <remarks>Use the context's logging methods to coordinate writes with logger replacement and disposal.</remarks>
    public ILogger Logger
    {
        get
        {
            lock (_gate)
                return _logger;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (ReferenceEquals(_logger, value))
                    return;

                ILogger previous = _logger;
                _logger = value;
                DisposeLogger(previous);
            }
        }
    }

    /// <summary>Gets the last exception thrown by a custom logger during logging or disposal.</summary>
    public Exception? LastLoggingError
    {
        get
        {
            lock (_gate)
                return _lastLoggingError;
        }
    }

    /// <inheritdoc cref="ILogger.IsEnabled"/>
    public bool IsEnabled(LogLevel level)
    {
        lock (_gate)
        {
            if (_disposed)
                return false;

            try
            {
                return _logger.IsEnabled(level);
            }
            catch (Exception error)
            {
                _lastLoggingError = error;
                return false;
            }
        }
    }

    /// <inheritdoc cref="ILogger.Log"/>
    /// <remarks>Logger failures are contained so they cannot replace an application exception.</remarks>
    public void Log(LogLevel level, string message, Exception? exception = null)
    {
        lock (_gate)
        {
            if (_disposed)
                return;

            try
            {
                if (_logger.IsEnabled(level))
                    _logger.Log(level, message, exception);
            }
            catch (Exception error)
            {
                _lastLoggingError = error;
            }
        }
    }

    /// <summary>Disables logging and disposes the owned logger, if disposable.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;

            _disposed = true;
            ILogger previous = _logger;
            _logger = NullLogger.Instance;
            DisposeLogger(previous);
        }
    }

    /// <summary>Disposes a logger without allowing a diagnostic failure to interrupt application cleanup.</summary>
    /// <param name="logger">The previously owned logger.</param>
    private void DisposeLogger(ILogger logger)
    {
        try
        {
            (logger as IDisposable)?.Dispose();
        }
        catch (Exception error)
        {
            _lastLoggingError = error;
        }
    }
}

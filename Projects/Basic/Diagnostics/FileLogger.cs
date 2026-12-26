using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

namespace Sachssoft.Engine.Diagnostics;

/// <summary>Writes severity-filtered, UTF-8 diagnostic records to a local file.</summary>
/// <remarks>Each accepted record is flushed and closed immediately. Writes through one instance are serialized.
/// File access failures are retained in <see cref="LastError"/> rather than thrown.</remarks>
public sealed class FileLogger : ILogger, IDisposable
{
    /// <summary>Encodes text without a byte order mark.</summary>
    private static readonly UTF8Encoding Encoding = new(false);

    /// <summary>Serializes access to the file and logger state.</summary>
    private readonly object _gate = new();

    /// <summary>Indicates that the logger has been disposed.</summary>
    private bool _disposed;

    /// <summary>Indicates that the initial file open has succeeded.</summary>
    private bool _started;

    /// <summary>Stores the most recent file access failure.</summary>
    private Exception? _lastError;

    /// <summary>Stores the minimum accepted severity.</summary>
    private LogLevel _minimumLevel;

    /// <summary>Initializes a logger for the specified file.</summary>
    /// <param name="filePath">The destination file path, resolved at construction.</param>
    /// <param name="minimumLevel">The lowest accepted severity.</param>
    /// <param name="append">Whether to preserve existing records on the first write.</param>
    /// <exception cref="ArgumentException">The path is invalid or empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The severity is not defined.</exception>
    public FileLogger(string filePath, LogLevel minimumLevel = LogLevel.Debug, bool append = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ValidateLevel(minimumLevel);
        FilePath = Path.GetFullPath(filePath);
        _minimumLevel = minimumLevel;
        Append = append;
    }

    /// <summary>Gets the absolute destination file path.</summary>
    public string FilePath { get; }

    /// <summary>Gets whether existing records are preserved on the first accepted write.</summary>
    public bool Append { get; }

    /// <summary>Gets or sets the lowest severity accepted by the logger.</summary>
    public LogLevel MinimumLevel
    {
        get
        {
            lock (_gate)
                return _minimumLevel;
        }
        set
        {
            ValidateLevel(value);
            lock (_gate)
                _minimumLevel = value;
        }
    }

    /// <summary>Gets the latest file access failure, or null after a successful write.</summary>
    public Exception? LastError
    {
        get
        {
            lock (_gate)
                return _lastError;
        }
    }

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel level)
    {
        lock (_gate)
            return !_disposed && level >= _minimumLevel && level <= LogLevel.Critical;
    }

    /// <inheritdoc/>
    public void Log(LogLevel level, string message, Exception? exception = null)
    {
        lock (_gate)
        {
            if (_disposed || level < _minimumLevel || level > LogLevel.Critical)
                return;

            ArgumentNullException.ThrowIfNull(message);
            try
            {
                if (Path.GetDirectoryName(FilePath) is { } directory)
                    Directory.CreateDirectory(directory);
                using (var stream = new FileStream(FilePath, Append || _started ? FileMode.Append : FileMode.Create,
                    FileAccess.Write, FileShare.Read))
                {
                    _started = true;
                    using var writer = new StreamWriter(stream, Encoding);
                    writer.WriteLine($"[{DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)}] [{level}] {message}");
                    if (exception is not null)
                        writer.WriteLine(exception);
                }
                _lastError = null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException or NotSupportedException)
            {
                _lastError = error;
            }
        }
    }

    /// <summary>Disables subsequent log records.</summary>
    public void Dispose()
    {
        lock (_gate)
            _disposed = true;
    }

    /// <summary>Checks that a configured severity is supported.</summary>
    /// <param name="level">The severity to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException">The severity is not defined.</exception>
    private static void ValidateLevel(LogLevel level)
    {
        if (level < LogLevel.Debug || level > LogLevel.Critical)
            throw new ArgumentOutOfRangeException(nameof(level));
    }
}

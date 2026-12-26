using Sachssoft.Engine.Diagnostics;

/// <summary>Tracks custom logger calls and simulates failures.</summary>
internal sealed class ProbeLogger : ILogger, IDisposable
{
    /// <summary>Gets the number of records received.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the number of disposal calls.</summary>
    public int DisposalCount { get; private set; }

    /// <summary>Gets or sets whether to fail while logging.</summary>
    public bool FailLogging { get; set; }

    /// <summary>Gets or sets whether to fail while checking severity.</summary>
    public bool FailFilter { get; set; }

    /// <summary>Gets or sets whether to fail while disposing.</summary>
    public bool FailDisposal { get; set; }

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel level) => FailFilter ? throw new IOException("Filter failed.") : true;

    /// <inheritdoc/>
    public void Log(LogLevel level, string message, Exception? exception = null)
    {
        if (FailLogging)
            throw new IOException("Write failed.");

        Count++;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        DisposalCount++;
        if (FailDisposal)
            throw new IOException("Disposal failed.");
    }
}

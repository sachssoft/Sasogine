using Sachssoft.Engine.Resources;

namespace LocalizationRuntime;

/// <summary>Counts reads from an embedded dictionary while delegating stream ownership to the asset loader.</summary>
internal sealed class CountingSource : ResourceSourceBase
{
    /// <summary>Stores the source adapted by the probe.</summary>
    private readonly ResourceSourceBase _source;

    /// <summary>Creates a counting resource source for a dictionary asset.</summary>
    /// <param name="source">The underlying dictionary source.</param>
    public CountingSource(ResourceSourceBase source)
    {
        _source = source;
    }

    /// <summary>Gets the number of opened streams.</summary>
    public int OpenCount
    {
        get;
        private set;
    }

    /// <inheritdoc/>
    protected override Stream OpenStream()
    {
        OpenCount++;
        return _source.GetStream();
    }

    /// <inheritdoc/>
    protected override Task<Stream> OpenStreamAsync(CancellationToken cancellationToken)
    {
        OpenCount++;
        return _source.GetStreamAsync(cancellationToken);
    }
}

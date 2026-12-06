using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Describes a script payload stored in an asset or referenced externally.</summary>
/// <remarks>Storage location and payload format are independent. The core never resolves arbitrary filesystem paths.</remarks>
public sealed class ScriptSource
{
    /// <summary>Creates a source descriptor with exactly one storage location.</summary>
    /// <param name="data">Inline immutable data, if present.</param>
    /// <param name="reference">External reference, if present.</param>
    /// <param name="format">Payload representation.</param>
    /// <param name="formatVersion">Optional engine-specific version.</param>
    private ScriptSource(ScriptData? data, string? reference, ScriptDataFormat format, string? formatVersion)
    {
        Data = data;
        Reference = reference;
        Format = format;
        FormatVersion = formatVersion;
    }

    /// <summary>Gets the storage location kind.</summary>
    public ScriptStorageMode StorageMode => Data != null ? ScriptStorageMode.Inline : ScriptStorageMode.Reference;

    /// <summary>Gets the format expected by the interpreter.</summary>
    public ScriptDataFormat Format { get; }

    /// <summary>Gets the optional engine-specific version.</summary>
    public string? FormatVersion { get; }

    /// <summary>Gets the inline data, or null for an external reference.</summary>
    public ScriptData? Data { get; }

    /// <summary>Gets the external reference, or null for inline data.</summary>
    public string? Reference { get; }

    /// <summary>Creates a descriptor for source or binary data stored with an asset.</summary>
    /// <param name="data">Immutable payload.</param>
    /// <returns>The inline descriptor.</returns>
    public static ScriptSource FromData(ScriptData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new ScriptSource(data, null, data.Format, data.FormatVersion);
    }

    /// <summary>Creates a descriptor for an external source or binary script.</summary>
    /// <param name="reference">Application-defined reference identifier.</param>
    /// <param name="format">Expected payload representation.</param>
    /// <param name="formatVersion">Optional engine-specific version.</param>
    /// <returns>The external descriptor.</returns>
    public static ScriptSource FromReference(string reference, ScriptDataFormat format, string? formatVersion = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        if (format != ScriptDataFormat.Source && format != ScriptDataFormat.Binary)
            throw new ArgumentOutOfRangeException(nameof(format));

        return new ScriptSource(null, reference, format, formatVersion);
    }

    /// <summary>Obtains an immutable payload through the configured storage mode.</summary>
    /// <param name="resolver">External resolver, required only for an external source.</param>
    /// <returns>The resolved source or binary data.</returns>
    /// <exception cref="InvalidOperationException">An external source has no resolver.</exception>
    public ScriptData Resolve(IScriptSourceResolver? resolver = null)
    {
        if (Data != null)
            return Data;

        if (resolver == null)
            throw new InvalidOperationException("An external script requires a source resolver.");

        return new ScriptData(Format, resolver.Resolve(Reference!).Span, FormatVersion);
    }
}

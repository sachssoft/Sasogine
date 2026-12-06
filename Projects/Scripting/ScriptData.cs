using System;
using System.Text;

namespace Sachssoft.Engine.Scripting;

/// <summary>Contains an immutable snapshot of source or binary script data.</summary>
public sealed class ScriptData
{
    /// <summary>Stores an independently owned copy of the payload.</summary>
    private readonly byte[] _bytes;

    /// <summary>Creates a snapshot of script data.</summary>
    /// <param name="format">Payload representation.</param>
    /// <param name="bytes">Source or binary bytes to copy.</param>
    /// <param name="formatVersion">Optional engine-specific format version.</param>
    /// <exception cref="ArgumentOutOfRangeException">The format is not supported by this data model.</exception>
    public ScriptData(ScriptDataFormat format, ReadOnlySpan<byte> bytes, string? formatVersion = null)
    {
        if (format != ScriptDataFormat.Source && format != ScriptDataFormat.Binary)
            throw new ArgumentOutOfRangeException(nameof(format));

        Format = format;
        FormatVersion = formatVersion;
        _bytes = bytes.ToArray();
    }

    /// <summary>Gets the representation of the payload.</summary>
    public ScriptDataFormat Format { get; }

    /// <summary>Gets the optional format version interpreted by the selected engine.</summary>
    public string? FormatVersion { get; }

    /// <summary>Gets the read-only payload bytes.</summary>
    public ReadOnlySpan<byte> Bytes => _bytes;

    /// <summary>Gets the number of payload bytes.</summary>
    public int Length => _bytes.Length;

    /// <summary>Encodes source text as UTF-8 data without a byte order mark.</summary>
    /// <param name="source">Script source text.</param>
    /// <param name="formatVersion">Optional engine-specific source format version.</param>
    /// <returns>The resulting source data.</returns>
    public static ScriptData FromText(string source, string? formatVersion = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new ScriptData(ScriptDataFormat.Source, Encoding.UTF8.GetBytes(source), formatVersion);
    }
}

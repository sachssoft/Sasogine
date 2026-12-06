using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Defines a separately implemented script language runtime.</summary>
/// <remarks>Engine implementations are responsible for interpreting their data format and creating isolated runtime state.</remarks>
public abstract class ScriptEngine
{
    /// <summary>Initializes an engine with a stable registration identifier.</summary>
    /// <param name="id">Language or runtime identifier.</param>
    protected ScriptEngine(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    /// <summary>Gets the stable identifier of the engine.</summary>
    public string Id { get; }

    /// <summary>Gets the optional compiler provided by the implementation.</summary>
    public virtual ScriptCompiler? Compiler => null;

    /// <summary>Determines whether this engine accepts a payload representation and version.</summary>
    /// <param name="format">Source or binary representation.</param>
    /// <param name="formatVersion">Optional engine-specific version.</param>
    /// <returns>True when the provided format is supported.</returns>
    public abstract bool SupportsFormat(ScriptDataFormat format, string? formatVersion);

    /// <summary>Creates a fresh runtime instance for the specified application context.</summary>
    /// <param name="data">Resolved script payload.</param>
    /// <param name="context">Per-instance execution context.</param>
    /// <returns>The new instance, owned by the caller.</returns>
    /// <exception cref="ArgumentException">The definition selects a different engine or the payload is unsupported.</exception>
    /// <exception cref="InvalidOperationException">The host does not permit scripting or the implementation returned no instance.</exception>
    public ScriptInstance CreateInstance(ScriptData data, ScriptContext context)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(context);

        if (!string.Equals(context.Definition.EngineId, Id, StringComparison.Ordinal))
            throw new ArgumentException("The definition selects a different script engine.", nameof(context));

        if (!context.Host.IsScriptingEnabled)
            throw new InvalidOperationException("Scripting is disabled for this host.");

        if (!SupportsFormat(data.Format, data.FormatVersion))
            throw new ArgumentException("The script format or version is unsupported.", nameof(data));

        return CreateInstanceCore(data, context) ??
            throw new InvalidOperationException("The script engine returned no instance.");
    }

    /// <summary>Creates a language-specific instance with independent runtime state.</summary>
    /// <param name="data">Validated source or binary data.</param>
    /// <param name="context">Restricted execution context.</param>
    /// <returns>A new independently owned instance.</returns>
    protected abstract ScriptInstance CreateInstanceCore(ScriptData data, ScriptContext context);
}

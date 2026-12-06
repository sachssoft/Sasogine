using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Provides an optional compiler implemented by an individual script language.</summary>
public abstract class ScriptCompiler
{
    /// <summary>Compiles source data to a binary representation supported by the associated engine.</summary>
    /// <param name="source">Script source data.</param>
    /// <returns>Immutable compiled binary data.</returns>
    /// <exception cref="ArgumentException">The input is not source data.</exception>
    /// <exception cref="InvalidOperationException">The compiler returned no valid binary payload.</exception>
    public ScriptData Compile(ScriptData source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source.Format != ScriptDataFormat.Source)
            throw new ArgumentException("Only source data can be compiled.", nameof(source));

        var result = CompileSource(source);

        if (result == null || result.Format != ScriptDataFormat.Binary)
            throw new InvalidOperationException("A script compiler must return binary data.");

        return result;
    }

    /// <summary>Compiles source data using the language-specific implementation.</summary>
    /// <param name="source">Source data validated by the public entry point.</param>
    /// <returns>The compiled binary script.</returns>
    protected abstract ScriptData CompileSource(ScriptData source);
}

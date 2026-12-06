using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Scripting;

/// <summary>Exposes only explicitly allowed application operations to a script instance.</summary>
/// <remarks>Implementations must enforce object and property permissions and avoid exposing unrestricted C# objects.</remarks>
public interface IScriptHost
{
    /// <summary>Gets whether script execution is currently permitted by the owning object or application.</summary>
    bool IsScriptingEnabled { get; }

    /// <summary>Attempts to read an explicitly exposed property.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Independent property value on success; otherwise null.</param>
    /// <returns>True when the host permits and supports the read.</returns>
    bool TryReadProperty(string name, [NotNullWhen(true)] out object? value);

    /// <summary>Attempts to assign a value to an explicitly exposed property.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Candidate value.</param>
    /// <returns>True when the host permits and accepts the write.</returns>
    bool TryWriteProperty(string name, object value);

    /// <summary>Gets the explicitly exposed application function names available to a language adapter.</summary>
    /// <returns>The allowed names, or an empty sequence when no names are exposed.</returns>
    IEnumerable<string> GetFunctionNames() => Array.Empty<string>();

    /// <summary>Attempts to invoke an explicitly exposed application function.</summary>
    /// <param name="name">The function name registered by the application.</param>
    /// <param name="arguments">Language-adapted invocation arguments.</param>
    /// <param name="result">The returned value, or null when the function has no result.</param>
    /// <returns>True when the host permits and executes the function.</returns>
    /// <remarks>The default implementation denies all function calls.</remarks>
    bool TryInvokeFunction(string name, IReadOnlyList<object?> arguments, out object? result)
    {
        result = null;
        return false;
    }
}

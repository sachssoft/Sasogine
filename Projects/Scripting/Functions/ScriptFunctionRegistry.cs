using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Scripting;

/// <summary>Stores an explicit allowlist of application functions for a script host.</summary>
/// <remarks>Registration and invocation take place on the owning application thread.</remarks>
public sealed class ScriptFunctionRegistry
{
    /// <summary>Stores registered functions using case-sensitive names.</summary>
    private readonly Dictionary<string, ScriptFunction> _functions = new(StringComparer.Ordinal);

    /// <summary>Gets the number of registered functions.</summary>
    public int Count => _functions.Count;

    /// <summary>Gets the currently registered script-visible names.</summary>
    public IEnumerable<string> Names => _functions.Keys;

    /// <summary>Registers a function under a unique script-visible name.</summary>
    /// <param name="name">Name exposed to the language adapter.</param>
    /// <param name="function">Application function to invoke.</param>
    /// <exception cref="ArgumentException">The name is empty or already registered.</exception>
    /// <exception cref="ArgumentNullException">The name or function is null.</exception>
    public void Register(string name, ScriptFunction function)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(function);

        _functions.Add(name, function);
    }

    /// <summary>Revokes a previously registered function.</summary>
    /// <param name="name">Script-visible function name.</param>
    /// <returns>True if the function was registered and removed.</returns>
    public bool Remove(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _functions.Remove(name);
    }

    /// <summary>Revokes all registered functions.</summary>
    public void Clear() => _functions.Clear();

    /// <summary>Invokes a registered function without exposing the delegate itself to a language runtime.</summary>
    /// <param name="name">Name of the registered function.</param>
    /// <param name="arguments">Arguments forwarded to the application function.</param>
    /// <param name="result">The returned value, or null if no result is available.</param>
    /// <returns>True if the function was registered and executed.</returns>
    /// <remarks>Application exceptions propagate to the caller. The host checks execution permissions before calling this method.</remarks>
    internal bool TryInvoke(string name, IReadOnlyList<object?> arguments, out object? result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(arguments);
        result = null;

        if (!_functions.TryGetValue(name, out var function))
            return false;

        result = function(arguments);
        return true;
    }
}

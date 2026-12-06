using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Scripting;

/// <summary>Represents one independently owned executable script state.</summary>
public abstract class ScriptInstance : IDisposable
{
    /// <summary>Initializes the instance with its execution context.</summary>
    /// <param name="context">The context assigned to this instance.</param>
    protected ScriptInstance(ScriptContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Context = context;
    }

    /// <summary>Gets the restricted execution context of this instance.</summary>
    public ScriptContext Context { get; }

    /// <summary>Invokes a named script function when it exists and the host permits execution.</summary>
    /// <param name="name">Function or lifecycle callback name.</param>
    /// <param name="arguments">Arguments explicitly supplied by the caller.</param>
    /// <param name="result">The function result, if present.</param>
    /// <returns>True when the function was invoked; false if absent or disabled.</returns>
    public bool TryInvoke(string name, IReadOnlyList<object?> arguments, out object? result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(arguments);
        result = null;

        if (!Context.Host.IsScriptingEnabled)
            return false;

        return TryInvokeCore(name, arguments, out result);
    }

    /// <summary>Releases per-instance interpreter resources and state.</summary>
    public abstract void Dispose();

    /// <summary>Invokes a function using the language-specific implementation.</summary>
    /// <param name="name">Function or callback name.</param>
    /// <param name="arguments">Explicit invocation arguments.</param>
    /// <param name="result">The function result, if any.</param>
    /// <returns>True when a function was found and executed; false when absent.</returns>
    protected abstract bool TryInvokeCore(string name, IReadOnlyList<object?> arguments, out object? result);
}

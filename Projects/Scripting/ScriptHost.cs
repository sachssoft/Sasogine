using Sachssoft.Engine.Properties;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Scripting;

/// <summary>Connects a script instance to explicitly authorized properties and application functions.</summary>
/// <remarks>
/// The host never discovers managed members through reflection and does not expose its provider.
/// Interpreter implementations must expose only the host operations, not unrestricted managed objects.
/// </remarks>
public sealed class ScriptHost : IScriptHost
{
    /// <summary>Provides the owning object's property state and execution permission.</summary>
    private readonly ICustomPropertyProvider _provider;

    /// <summary>Contains the optional application-owned function allowlist.</summary>
    private readonly ScriptFunctionRegistry? _functions;

    /// <summary>Creates a host for an engine object or application-owned property provider.</summary>
    /// <param name="provider">Provider whose permission flags and property values are evaluated on every access.</param>
    /// <param name="functions">Optional growable allowlist of application functions.</param>
    public ScriptHost(ICustomPropertyProvider provider, ScriptFunctionRegistry? functions = null)
    {
        ArgumentNullException.ThrowIfNull(provider);

        _provider = provider;
        _functions = functions;
    }

    /// <inheritdoc/>
    public bool IsScriptingEnabled => _provider.IsScriptingEnabled;

    /// <inheritdoc/>
    public bool TryReadProperty(string name, [NotNullWhen(true)] out object? value)
    {
        return _provider.TryReadScriptProperty(name, out value);
    }

    /// <inheritdoc/>
    public bool TryWriteProperty(string name, object value)
    {
        return _provider.TryWriteScriptProperty(name, value);
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetFunctionNames() =>
        IsScriptingEnabled && _functions != null ? _functions.Names : Array.Empty<string>();

    /// <inheritdoc/>
    public bool TryInvokeFunction(string name, IReadOnlyList<object?> arguments, out object? result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(arguments);
        result = null;

        if (!IsScriptingEnabled || _functions == null)
            return false;

        return _functions.TryInvoke(name, arguments, out result);
    }
}

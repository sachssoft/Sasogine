using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Provides the restricted application context for a single script instance.</summary>
public sealed class ScriptContext
{
    /// <summary>Creates an execution context without exposing an unrestricted target object.</summary>
    /// <param name="definition">The authored script definition.</param>
    /// <param name="host">The application's restricted host.</param>
    public ScriptContext(ScriptDefinition definition, IScriptHost host)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(host);

        Definition = definition;
        Host = host;
    }

    /// <summary>Gets the authored script definition.</summary>
    public ScriptDefinition Definition { get; }

    /// <summary>Gets the host used to access explicitly exposed application data.</summary>
    public IScriptHost Host { get; }
}

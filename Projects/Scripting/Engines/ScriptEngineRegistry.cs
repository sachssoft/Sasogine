using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Scripting;

/// <summary>Registers independent script runtime implementations by stable identifier.</summary>
/// <remarks>The registry does not own the registered engines or their instances.</remarks>
public sealed class ScriptEngineRegistry
{
    /// <summary>Stores engines using case-sensitive stable identifiers.</summary>
    private readonly Dictionary<string, ScriptEngine> _engines = new(StringComparer.Ordinal);

    /// <summary>Gets the registered implementations.</summary>
    public IEnumerable<ScriptEngine> Engines => _engines.Values;

    /// <summary>Registers an engine without replacing an existing identifier.</summary>
    /// <param name="engine">Implementation to register.</param>
    /// <exception cref="ArgumentException">The identifier is already registered.</exception>
    public void Register(ScriptEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        _engines.Add(engine.Id, engine);
    }

    /// <summary>Gets the engine associated with an identifier.</summary>
    /// <param name="id">Stable engine identifier.</param>
    /// <returns>The registered engine.</returns>
    /// <exception cref="KeyNotFoundException">No engine is registered for the identifier.</exception>
    public ScriptEngine Get(string id) => _engines[id];

    /// <summary>Attempts to retrieve an engine associated with an identifier.</summary>
    /// <param name="id">Stable engine identifier.</param>
    /// <param name="engine">The registered engine, or null when absent.</param>
    /// <returns>True when an engine is registered.</returns>
    public bool TryGet(string id, [NotNullWhen(true)] out ScriptEngine? engine) => _engines.TryGetValue(id, out engine);
}

using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Defines an authored script and the engine required to execute it.</summary>
/// <remarks>Definitions may be shared by multiple objects; executable state belongs to individual instances.</remarks>
public sealed class ScriptDefinition : IDefinition
{
    /// <summary>Creates a script definition with an independent identity and execution engine.</summary>
    /// <param name="id">Stable script identifier within its owning asset or collection.</param>
    /// <param name="engineId">Stable identifier of the required interpreter implementation.</param>
    /// <param name="source">Inline or external payload descriptor.</param>
    public ScriptDefinition(string id, string engineId, ScriptSource source)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(engineId);
        ArgumentNullException.ThrowIfNull(source);

        Id = id;
        EngineId = engineId;
        Source = source;
    }

    /// <summary>Gets the stable script identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the identifier used to select a registered script engine.</summary>
    public string EngineId { get; }

    /// <summary>Gets the authored payload descriptor.</summary>
    public ScriptSource Source { get; }
}

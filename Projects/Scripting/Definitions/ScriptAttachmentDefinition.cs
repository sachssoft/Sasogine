using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Stores the authored definition and enable flag of a script attachment.</summary>
public sealed class ScriptAttachmentDefinition : IDefinition
{
    /// <summary>Creates a configuration entry without interpreter state.</summary>
    /// <param name="script">Authored script definition.</param>
    /// <param name="isEnabled">Initial attachment enable flag.</param>
    public ScriptAttachmentDefinition(ScriptDefinition script, bool isEnabled = true)
    {
        ArgumentNullException.ThrowIfNull(script);
        Script = script;
        IsEnabled = isEnabled;
    }

    /// <summary>Gets the authored script.</summary>
    public ScriptDefinition Script { get; }

    /// <summary>Gets the configured attachment enable flag.</summary>
    public bool IsEnabled { get; }
}

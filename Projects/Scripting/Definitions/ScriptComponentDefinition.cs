using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Scripting;

/// <summary>Stores the authored configuration of an optional script component independently of runtime state.</summary>
public sealed class ScriptComponentDefinition : IDefinition
{
    /// <summary>Creates an immutable component configuration.</summary>
    /// <param name="scripts">Configured attachments in execution order.</param>
    /// <param name="isEnabled">Component enable flag.</param>
    /// <param name="allowNonGameExecution">Whether automatic non-game scene callbacks are permitted.</param>
    /// <param name="enableDrawCallback">Whether scene draw callbacks are dispatched.</param>
    /// <exception cref="ArgumentException">An attachment is null or has a duplicate identifier.</exception>
    public ScriptComponentDefinition(IEnumerable<ScriptAttachmentDefinition> scripts, bool isEnabled = true,
        bool allowNonGameExecution = false, bool enableDrawCallback = false)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<ScriptAttachmentDefinition>();

        foreach (var script in scripts)
        {
            if (script == null || !ids.Add(script.Script.Id))
                throw new ArgumentException("Script attachments must have unique identifiers.", nameof(scripts));

            entries.Add(script);
        }

        Scripts = entries.AsReadOnly();
        IsEnabled = isEnabled;
        AllowNonGameExecution = allowNonGameExecution;
        EnableDrawCallback = enableDrawCallback;
    }

    /// <summary>Gets the configured scripts in execution order.</summary>
    public IReadOnlyList<ScriptAttachmentDefinition> Scripts { get; }

    /// <summary>Gets the component enable flag.</summary>
    public bool IsEnabled { get; }

    /// <summary>Gets whether automatic callbacks outside game mode are permitted.</summary>
    public bool AllowNonGameExecution { get; }

    /// <summary>Gets whether the draw callback is enabled.</summary>
    public bool EnableDrawCallback { get; }
}

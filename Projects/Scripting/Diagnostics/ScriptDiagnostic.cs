using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Reports a script fault, its context and the complete original error.</summary>
public sealed class ScriptDiagnostic : EventArgs
{
    /// <summary>Creates a diagnostic for a failed operation on an attachment.</summary>
    /// <param name="definition">Affected script.</param>
    /// <param name="operation">Failed operation.</param>
    /// <param name="error">Original error, including any cleanup failures.</param>
    /// <param name="callbackName">Optional callback name.</param>
    /// <param name="line">Optional source line.</param>
    /// <param name="column">Optional source column.</param>
    public ScriptDiagnostic(ScriptDefinition definition, ScriptOperation operation, Exception error,
        string? callbackName = null, int? line = null, int? column = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(error);

        Definition = definition;
        Operation = operation;
        Error = error;
        CallbackName = callbackName;
        Line = line;
        Column = column;
    }

    /// <summary>Gets the affected script definition.</summary>
    public ScriptDefinition Definition { get; }

    /// <summary>Gets the failed operation.</summary>
    public ScriptOperation Operation { get; }

    /// <summary>Gets the original failure and any errors during resource cleanup.</summary>
    public Exception Error { get; }

    /// <summary>Gets the callback name, when supplied.</summary>
    public string? CallbackName { get; }

    /// <summary>Gets the optional source line.</summary>
    public int? Line { get; }

    /// <summary>Gets the optional source column.</summary>
    public int? Column { get; }
}

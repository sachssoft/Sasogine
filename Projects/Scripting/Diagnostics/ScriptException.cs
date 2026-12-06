using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Associates an interpreter or source error with a script and operation.</summary>
public sealed class ScriptException : Exception
{
    /// <summary>Creates a contextual script exception while preserving the original error.</summary>
    /// <param name="definition">Affected authored script.</param>
    /// <param name="operation">Operation that failed.</param>
    /// <param name="innerException">Original failure.</param>
    /// <param name="callbackName">Optional callback name.</param>
    /// <param name="line">Optional one-based source line reported by an interpreter.</param>
    /// <param name="column">Optional one-based source column reported by an interpreter.</param>
    public ScriptException(ScriptDefinition definition, ScriptOperation operation, Exception innerException,
        string? callbackName = null, int? line = null, int? column = null)
        : base(CreateMessage(definition, operation, callbackName), innerException)
    {
        ArgumentNullException.ThrowIfNull(innerException);

        Definition = definition;
        Operation = operation;
        CallbackName = callbackName;
        Line = line;
        Column = column;
    }

    /// <summary>Gets the affected script definition.</summary>
    public ScriptDefinition Definition { get; }

    /// <summary>Gets the failed operation.</summary>
    public ScriptOperation Operation { get; }

    /// <summary>Gets the callback name when the failure occurred during invocation.</summary>
    public string? CallbackName { get; }

    /// <summary>Gets the optional source line supplied by the interpreter.</summary>
    public int? Line { get; }

    /// <summary>Gets the optional source column supplied by the interpreter.</summary>
    public int? Column { get; }

    /// <summary>Creates a message identifying a script without including its payload.</summary>
    /// <param name="definition">Affected definition.</param>
    /// <param name="operation">Failed operation.</param>
    /// <param name="callbackName">Optional callback name.</param>
    /// <returns>The contextual error message.</returns>
    private static string CreateMessage(ScriptDefinition definition, ScriptOperation operation, string? callbackName)
    {
        ArgumentNullException.ThrowIfNull(definition);
        string callback = callbackName == null ? string.Empty : $" ({callbackName})";
        return $"Script '{definition.Id}' using engine '{definition.EngineId}' failed during {operation}{callback}.";
    }
}

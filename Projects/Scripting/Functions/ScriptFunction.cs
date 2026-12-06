using System.Collections.Generic;

namespace Sachssoft.Engine.Scripting;

/// <summary>Represents an explicitly exposed application function callable by a script.</summary>
/// <param name="arguments">Language-adapted arguments supplied by the script.</param>
/// <returns>The application result, or null when the function has no return value.</returns>
/// <remarks>
/// The registered function is responsible for validating argument types, ranges and application permissions.
/// The language adapter must marshal only permitted values, rather than exposing arbitrary CLR objects.
/// </remarks>
public delegate object? ScriptFunction(IReadOnlyList<object?> arguments);

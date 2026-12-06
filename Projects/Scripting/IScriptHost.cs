using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Scripting;

/// <summary>Exposes only explicitly allowed application operations to a script instance.</summary>
/// <remarks>Implementations must enforce object and property permissions and avoid exposing unrestricted C# objects.</remarks>
public interface IScriptHost
{
    /// <summary>Gets whether script execution is currently permitted by the owning object or application.</summary>
    bool IsScriptingEnabled { get; }

    /// <summary>Attempts to read an explicitly exposed property.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Independent property value on success; otherwise null.</param>
    /// <returns>True when the host permits and supports the read.</returns>
    bool TryReadProperty(string name, [NotNullWhen(true)] out object? value);

    /// <summary>Attempts to assign a value to an explicitly exposed property.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Candidate value.</param>
    /// <returns>True when the host permits and accepts the write.</returns>
    bool TryWriteProperty(string name, object value);
}

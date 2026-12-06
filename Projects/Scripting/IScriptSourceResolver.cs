using System;

namespace Sachssoft.Engine.Scripting;

/// <summary>Resolves external script references using application-defined asset and access rules.</summary>
public interface IScriptSourceResolver
{
    /// <summary>Reads the bytes identified by an external reference.</summary>
    /// <param name="reference">Application-owned asset identifier or file reference.</param>
    /// <returns>The resolved bytes.</returns>
    /// <remarks>The implementation must validate permissions, path boundaries and any size limits.</remarks>
    ReadOnlyMemory<byte> Resolve(string reference);
}

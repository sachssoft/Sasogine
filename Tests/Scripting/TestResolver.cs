using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Resolves exactly one in-memory reference and tracks resolution requests.</summary>
internal sealed class TestResolver : IScriptSourceResolver
{
    /// <summary>Gets the number of calls to the resolver.</summary>
    public int Count
    {
        get;
        private set;
    }

    /// <inheritdoc/>
    public ReadOnlyMemory<byte> Resolve(string reference)
    {
        Count++;

        if (reference != "scripts/test")
            throw new InvalidOperationException("Unapproved script reference.");

        return new byte[] { 1, 2, 3 };
    }
}

using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Produces a test-only binary representation without invoking an interpreter.</summary>
internal sealed class TestCompiler : ScriptCompiler
{
    /// <inheritdoc/>
    protected override ScriptData CompileSource(ScriptData source) =>
        new(ScriptDataFormat.Binary, source.Bytes, "test-v1");
}

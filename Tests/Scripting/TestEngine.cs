using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Records independently created script instances without interpreting executable code.</summary>
internal sealed class TestEngine : ScriptEngine
{
    /// <summary>Compiler that produces a deterministic binary fixture.</summary>
    private readonly TestCompiler _compiler = new();

    /// <summary>Creates the engine with a stable test-only identifier.</summary>
    public TestEngine() : base("test")
    {
    }

    /// <summary>Gets or sets whether callback strings are recorded outside performance measurements.</summary>
    public bool RecordCalls
    {
        get;
        set;
    } = true;

    /// <summary>Gets the ordered log of callbacks and disposals.</summary>
    public List<string> Calls
    {
        get;
    } = new();

    /// <summary>Gets the instances created by the service.</summary>
    public List<TestInstance> Instances
    {
        get;
    } = new();

    /// <summary>Gets or sets the identifier whose update callback should throw.</summary>
    public string? FailingId
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public override ScriptCompiler Compiler => _compiler;

    /// <inheritdoc/>
    public override bool SupportsFormat(ScriptDataFormat format, string? formatVersion) =>
        (format == ScriptDataFormat.Source && formatVersion == null) ||
        (format == ScriptDataFormat.Binary && formatVersion == "test-v1");

    /// <inheritdoc/>
    protected override ScriptInstance CreateInstanceCore(ScriptData data, ScriptContext context)
    {
        var instance = new TestInstance(this, context);
        Instances.Add(instance);
        return instance;
    }
}

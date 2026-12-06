using Sachssoft.Engine.Scripting;

namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Records callback order, tracks independent update state and models a runtime failure.</summary>
internal sealed class TestInstance : ScriptInstance
{
    /// <summary>Engine containing the shared diagnostic log and fault configuration.</summary>
    private readonly TestEngine _engine;

    /// <summary>Creates an isolated instance associated with one attachment.</summary>
    /// <param name="engine">Recording engine.</param>
    /// <param name="context">Restricted execution context.</param>
    public TestInstance(TestEngine engine, ScriptContext context) : base(context)
    {
        _engine = engine;
    }

    /// <summary>Gets the number of successful update callbacks on this instance.</summary>
    public int UpdateCount
    {
        get;
        private set;
    }

    /// <summary>Gets whether this instance has been disposed.</summary>
    public bool IsDisposed
    {
        get;
        private set;
    }

    /// <inheritdoc/>
    public override void Dispose()
    {
        Check.Require(!IsDisposed, "An instance was disposed twice.");
        IsDisposed = true;
        _engine.Calls.Add($"{Context.Definition.Id}:dispose");
    }

    /// <inheritdoc/>
    protected override bool TryInvokeCore(string name, IReadOnlyList<object?> arguments, out object? result)
    {
        Check.Require(!IsDisposed, "Disposed instance received a callback.");
        result = null;

        if (name == "Missing")
            return false;

        if (_engine.RecordCalls)
            _engine.Calls.Add($"{Context.Definition.Id}:{name}");

        if (name == ScriptLifecycle.Update)
        {
            if (_engine.FailingId == Context.Definition.Id)
                throw new ScriptException(Context.Definition, ScriptOperation.Callback,
                    new InvalidOperationException("Test fault."), name, 12, 4);

            UpdateCount++;
        }

        return true;
    }
}

namespace Sachssoft.Engine.Scripting;

/// <summary>Identifies the operation in which a script error occurred.</summary>
public enum ScriptOperation
{
    /// <summary>Resolving an authored script or selecting its engine.</summary>
    Resolve,

    /// <summary>Creating or activating a runtime instance.</summary>
    Create,

    /// <summary>Compiling source data for export.</summary>
    Compile,

    /// <summary>Invoking an application or lifecycle callback.</summary>
    Callback,

    /// <summary>Releasing interpreter resources.</summary>
    Dispose
}

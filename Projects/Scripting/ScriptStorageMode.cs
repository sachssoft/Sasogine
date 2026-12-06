namespace Sachssoft.Engine.Scripting;

/// <summary>Identifies where the script payload is stored.</summary>
public enum ScriptStorageMode
{
    /// <summary>Data stored directly in an application-owned asset or definition.</summary>
    Inline,

    /// <summary>Data resolved through an application-owned external reference.</summary>
    Reference
}

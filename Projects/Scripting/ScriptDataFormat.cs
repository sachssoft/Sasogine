namespace Sachssoft.Engine.Scripting;

/// <summary>Identifies the representation of script payload data independently of storage.</summary>
public enum ScriptDataFormat
{
    /// <summary>Script source in an encoding understood by its engine.</summary>
    Source,

    /// <summary>Engine-specific binary data or bytecode.</summary>
    Binary
}

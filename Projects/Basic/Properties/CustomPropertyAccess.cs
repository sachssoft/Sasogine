using System;

namespace Sachssoft.Engine.Properties;

/// <summary>
/// Defines the operations that a script may perform on a custom property.
/// </summary>
[Flags]
public enum CustomPropertyAccess
{
    /// <summary>No script access is permitted.</summary>
    None = 0,

    /// <summary>Scripts may read the value.</summary>
    Read = 1,

    /// <summary>Scripts may change the value.</summary>
    Write = 2,

    /// <summary>Scripts may read and change the value.</summary>
    ReadWrite = Read | Write
}


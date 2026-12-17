using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class ReferencePicker<T> where T : class, IEngineReferenceable
{
    /// <summary>
    /// Gets or sets the reference. User selection replaces it instead of mutating a shared instance.
    /// </summary>
    public Reference<T>? Value
    {
        get => _value;
        set
        {
            if (SetNotify(ref _value, value, ValueArgs)) ReferenceId = value?.Id;
        }
    }
}

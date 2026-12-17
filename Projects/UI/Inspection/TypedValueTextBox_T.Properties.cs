using System.ComponentModel;
using Microsoft.Xna.Framework.Input;

namespace Sachssoft.Engine.Controls.Inspection;

public sealed partial class TypedValueTextBox<T>
{
    /// <summary>
    /// Gets or sets the last committed value, preserving text currently being edited.
    /// </summary>
    public T Value
    {
        get => _value;
        set
        {
            if (SetNotify(ref _value, value, ValueArgs))
            {
                if (!IsFocused)
                    Sync();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}

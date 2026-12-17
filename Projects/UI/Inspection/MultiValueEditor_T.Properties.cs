using Sachssoft.Engine;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Inspection;

public sealed partial class MultiValueEditor<T> where T : struct
{
    /// <summary>
    /// Gets the individual fields in component order.
    /// </summary>
    public IReadOnlyList<ValueTextBox> Editors => _editorView;

    /// <summary>
    /// Gets or sets the composite value without replacing existing component controls.
    /// </summary>
    public T Value
    {
        get => _value;
        set
        {
            if (SetNotify(ref _value, value, ValueArgs))
            {
                DisplayValue();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    internal Func<T>? ReadCurrent { get; set; }
}

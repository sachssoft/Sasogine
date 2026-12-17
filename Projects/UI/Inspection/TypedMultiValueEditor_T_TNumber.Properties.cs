using Sachssoft.Engine;
using System.ComponentModel;
using System.Numerics;

namespace Sachssoft.Engine.Controls.Inspection;

public sealed partial class TypedMultiValueEditor<T, TNumber> where T : struct where TNumber : struct, INumber<TNumber>
{
    /// <summary>
    /// Gets fields in descriptor order.
    /// </summary>
    public IReadOnlyList<TypedValueTextBox<TNumber>> Editors => _editorView;

    /// <summary>
    /// Gets or sets the complete value without recreating component controls.
    /// </summary>
    public T Value
    {
        get => _value;
        set
        {
            if (_comparer.Equals(_value, value))
            {
                _value = value;
                return;
            }

            T previous = _value;
            _value = value;
            NotifyPropertyChanged(ValueArgs);
            _updating = true;
            try
            {
                for (int i = 0; i < _editors.Length; i++)
                    _editors[i].Value = _components[i].Read(value);
            }
            finally
            {
                _updating = false;
            }

            try
            {
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
            catch
            {
                _value = previous;
                _updating = true;
                try
                {
                    for (int i = 0; i < _editors.Length; i++)
                        _editors[i].Value = _components[i].Read(previous);
                }
                finally
                {
                    _updating = false;
                }

                NotifyPropertyChanged(ValueArgs);
                throw;
            }
        }
    }

    internal Func<T>? ReadCurrent { get; set; }

    internal IEqualityComparer<T> ValueComparer => _comparer;
}

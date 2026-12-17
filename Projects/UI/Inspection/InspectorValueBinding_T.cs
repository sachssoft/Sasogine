using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Inspection;
/// <summary>
/// Synchronizes an explicitly described value without discovering members.
/// </summary>
internal sealed class InspectorValueBinding<T> : IInspectorBinding
{
    private readonly Func<T> _read;
    private readonly Action<T> _display;
    private readonly Action<T> _write;
    private readonly INotifyPropertyChanged? _source;
    private readonly string? _name;
    private readonly IEqualityComparer<T> _comparer;
    private bool _applying;
    private bool _connected;
    private bool _dirty = true;
    private bool _hasValue;
    private bool _released;
    private T _last = default!;
    internal InspectorValueBinding(Func<T> read, Action<T> write, Action<T> display, INotifyPropertyChanged? source, string? name, IEqualityComparer<T>? comparer = null)
    {
        _read = read;
        _write = write;
        _display = display;
        _source = source;
        _name = name;
        _comparer = comparer ?? EqualityComparer<T>.Default;
    }

    /// <summary>
    /// Performs the connect operation.
    /// </summary>
    public void Connect()
    {
        if (_connected || _released)
            return;
        _connected = true;
        _dirty = true;
        if (_source is not null)
            _source.PropertyChanged += Changed;
    }

    /// <summary>
    /// Performs the disconnect operation.
    /// </summary>
    public void Disconnect()
    {
        if (!_connected)
            return;
        if (_source is not null)
            _source.PropertyChanged -= Changed;
        _connected = false;
    }

    /// <inheritdoc/>
    public void Release()
    {
        _released = true;
        Disconnect();
    }

    private void Changed(object? sender, PropertyChangedEventArgs args)
    {
        if (string.IsNullOrEmpty(args.PropertyName) || _name is null || args.PropertyName == _name)
            _dirty = true;
    }

    internal void SetValue(T value)
    {
        if (_applying || _released)
            return;
        _applying = true;
        try
        {
            _write(value);
        }
        finally
        {
            _applying = false;
            _dirty = true;
            _hasValue = false;
        }

        Update();
    }

    /// <summary>
    /// Performs the update operation.
    /// </summary>
    public void Update()
    {
        if (_released || _applying || (_source is not null && !_dirty))
            return;
        _dirty = false;
        _applying = true;
        try
        {
            T value = _read();
            if (_hasValue && _comparer.Equals(_last, value))
                return;
            _display(value);
            _last = value;
            _hasValue = true;
        }
        catch
        {
            _dirty = true;
            throw;
        }
        finally
        {
            _applying = false;
        }
    }
}

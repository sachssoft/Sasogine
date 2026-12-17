using System.ComponentModel;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// Edits an engine reference and accepts only objects assignable to the declared target type.
/// </summary>
/// <typeparam name="T">The referenced engine object type.</typeparam>
public sealed class ReferencePicker<T> : ReferencePicker where T : class, IEngineReferenceable
{
    /// <summary>Identifies changes to Value.</summary>
    private static readonly PropertyChangedEventArgs ValueArgs = new(nameof(Value));

    /// <summary>Stores value.</summary>
    private Reference<T>? _value;

    /// <summary>
    /// Gets or sets the reference. User selection replaces it instead of mutating a shared instance.
    /// </summary>
    public Reference<T>? Value
    {
        get => _value;
        set
        {
            bool changed = !ReferenceEquals(_value, value);
            _value = value;
            ReferenceId = NormalizeId(value?.Id);
            if (changed)
                NotifyPropertyChanged(ValueArgs);
        }
    }

    /// <summary>Normalizes an empty reference to the base picker's null identifier.</summary>
    /// <param name="id">The identifier stored in the typed reference.</param>
    /// <returns>The identifier or null for an empty reference.</returns>
    private static string? NormalizeId(string? id) => string.IsNullOrEmpty(id) ? null : id;

    /// <inheritdoc/>
    protected override bool Accepts(AssetItem asset) => asset.Target is T;

    /// <inheritdoc/>
    protected override void OnReferenceChanged()
    {
        if (NormalizeId(_value?.Id) != ReferenceId)
            SetNotify(ref _value, ReferenceId is null ? null : new Reference<T>(ReferenceId), ValueArgs);
        base.OnReferenceChanged();
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        // Reference<T>.Id itself is mutable and does not expose notifications.
        string? id = NormalizeId(_value?.Id);
        if (id != ReferenceId) ReferenceId = id;
    }
}

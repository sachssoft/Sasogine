using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class ReferencePicker
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "ReferencePicker";

    /// <summary>
    /// Gets or sets the available metadata snapshot.
    /// </summary>
    public IReadOnlyList<AssetItem> Source
    {
        get => _source;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetNotify(ref _source, value, SourceArgs))
                RefreshDisplay();
        }
    }

    /// <summary>
    /// Gets or sets an additional application filter.
    /// </summary>
    public Predicate<AssetItem>? Filter
    {
        get => _filter;
        set
        {
            if (SetNotify(ref _filter, value, FilterArgs))
                RefreshDisplay();
        }
    }

    /// <summary>
    /// Gets or sets the referenced identifier, including unresolved identifiers.
    /// </summary>
    public string? ReferenceId
    {
        get => _referenceId;
        set
        {
            if (SetNotify(ref _referenceId, string.IsNullOrEmpty(value) ? null : value, ReferenceIdArgs))
            {
                RefreshDisplay();
                OnReferenceChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the user may clear this optional reference.
    /// </summary>
    public bool AllowClear
    {
        get => _allowClear;
        set
        {
            if (SetNotify(ref _allowClear, value, AllowClearArgs))
                RefreshDisplay();
        }
    }

    /// <summary>
    /// Gets whether the current identifier resolves to a compatible source entry.
    /// </summary>
    public bool IsResolved => _resolved;

    /// <summary>
    /// Gets the read-only display field.
    /// </summary>
    public TextBox Identifier => _identifier;

    /// <summary>
    /// Gets the browse button.
    /// </summary>
    public Button BrowseButton => _browseButton;

    /// <summary>
    /// Gets the clear button.
    /// </summary>
    public Button ClearButton => _clearButton;

    /// <summary>
    /// Gets the currently open asset dialog.
    /// </summary>
    public AssetPickerDialog? ActiveDialog { get; private set; }
}

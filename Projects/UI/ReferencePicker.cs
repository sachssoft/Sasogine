using System.ComponentModel;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// Displays an identifier with browse/clear controls and a filtered asset picker.
/// </summary>
public partial class ReferencePicker : ContentControl
{
    /// <summary>Identifies changes to NoReferenceText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NoReferenceTextChangedArgs = new(nameof(NoReferenceText));

    /// <summary>Stores the configured NoReferenceText value.</summary>
    private string _noReferenceText = "No reference";

    /// <summary>Identifies changes to MissingReferenceFormat.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MissingReferenceFormatChangedArgs = new(nameof(MissingReferenceFormat));

    /// <summary>Stores the configured MissingReferenceFormat value.</summary>
    private string _missingReferenceFormat = "Missing: {0}";

    /// <summary>Identifies changes to NoneText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NoneTextChangedArgs = new(nameof(NoneText));

    /// <summary>Stores the configured NoneText value.</summary>
    private string _noneText = "None";

    /// <summary>Identifies changes to AllowClear.</summary>
    private static readonly PropertyChangedEventArgs AllowClearArgs = new(nameof(AllowClear));

    /// <summary>Identifies changes to Filter.</summary>
    private static readonly PropertyChangedEventArgs FilterArgs = new(nameof(Filter));

    /// <summary>Identifies changes to IsResolved.</summary>
    private static readonly PropertyChangedEventArgs IsResolvedArgs = new(nameof(IsResolved));

    /// <summary>Identifies changes to ReferenceId.</summary>
    private static readonly PropertyChangedEventArgs ReferenceIdArgs = new(nameof(ReferenceId));

    /// <summary>Identifies changes to Source.</summary>
    private static readonly PropertyChangedEventArgs SourceArgs = new(nameof(Source));

    /// <summary>Retains the identifier control.</summary>
    private readonly TextBox _identifier = new()
    {
        IsReadOnly = true,
        Height = 32
    };

    /// <summary>Retains the browse button control.</summary>
    private readonly Button _browseButton = new()
    {
        Content = new TextBlock
        {
            Text = "Browse"
        }
    };

    /// <summary>Retains the clear button control.</summary>
    private readonly Button _clearButton = new()
    {
        Content = new TextBlock
        {
            Text = "×"
        }
    };

    /// <summary>Stores source.</summary>
    private IReadOnlyList<AssetItem> _source = Array.Empty<AssetItem>();

    /// <summary>Stores filter.</summary>
    private Predicate<AssetItem>? _filter;

    /// <summary>Stores allow clear.</summary>
    private bool _allowClear = true;

    /// <summary>Stores resolved.</summary>
    private bool _resolved;

    /// <summary>Stores reference id.</summary>
    private string? _referenceId;

    /// <summary>
    /// Occurs after the referenced identifier changes.
    /// </summary>
    public event EventHandler? ReferenceChanged;

    /// <summary>
    /// Creates the compact reference field.
    /// </summary>
    public ReferencePicker()
    {
        var grid = new Grid
        {
            Spacing = 4
        };
        grid.Columns.Add(new GridColumn { Width = GridLength.Proportion() });
        grid.Columns.Add(new GridColumn { Width = new GridLength(74) });
        grid.Columns.Add(new GridColumn { Width = new GridLength(32) });
        grid.Children.Add(Identifier);
        grid.Cells.Put(Identifier, column: 0);
        grid.Children.Add(BrowseButton);
        grid.Cells.Put(BrowseButton, column: 1);
        grid.Children.Add(ClearButton);
        grid.Cells.Put(ClearButton, column: 2);
        BrowseButton.Clicked += (_, _) => Browse();
        ClearButton.Clicked += (_, _) => ClearReference();
        Content = grid;
        RefreshDisplay();
    }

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

    /// <summary>
    /// Gets or sets the application callback for configuring newly created asset dialogs.
    /// </summary>
    public Action<AssetPickerDialog>? ConfigureAssetDialog
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets the caption displayed when no reference is selected.
    /// </summary>
    public string NoneText
    {
        get => _noneText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (SetNotify(ref _noneText, value, NoneTextChangedArgs))
                RefreshDisplay();
        }
    }

    /// <summary>
    /// Gets or sets the format for unresolved reference identifiers.
    /// </summary>
    public string MissingReferenceFormat
    {
        get => _missingReferenceFormat;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _ = string.Format(value, string.Empty);
            if (SetNotify(ref _missingReferenceFormat, value, MissingReferenceFormatChangedArgs))
                RefreshDisplay();
        }
    }

    /// <summary>
    /// Gets or sets the tooltip displayed when no reference is selected.
    /// </summary>
    public string NoReferenceText
    {
        get => _noReferenceText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (SetNotify(ref _noReferenceText, value, NoReferenceTextChangedArgs))
                RefreshDisplay();
        }
    }

    /// <summary>
    /// Checks compatibility through explicit typed overrides, without reflection.
    /// </summary>
    protected virtual bool Accepts(AssetItem asset) => true;

    /// <summary>
    /// Checks whether a drag payload or explicit selection is compatible.
    /// </summary>
    public bool CanSelectAsset(AssetItem asset)
    {
        ArgumentNullException.ThrowIfNull(asset);
        return Matches(asset);
    }

    private bool Matches(AssetItem asset) => Accepts(asset) && (Filter is null || Filter(asset));

    private AssetItem? FindReference()
    {
        foreach (AssetItem asset in Source)
            if (asset.Id == ReferenceId && Matches(asset))
                return asset;
        return null;
    }

    /// <summary>
    /// Refreshes names and availability after changing an existing source collection.
    /// </summary>
    public void RefreshDisplay()
    {
        AssetItem? asset = FindReference();
        SetNotify(ref _resolved, asset is not null, IsResolvedArgs);
        Identifier.Text = ReferenceId is null ? NoneText : asset?.Name ?? string.Format(MissingReferenceFormat, ReferenceId);
        Identifier.ToolTip = ReferenceId ?? NoReferenceText;
        ClearButton.IsEnabled = AllowClear && ReferenceId is not null;
        if (ActiveDialog is AssetPickerDialog dialog)
        {
            if (!ReferenceEquals(dialog.Assets.Source, Source))
                dialog.Assets.Source = Source;
            else
                dialog.Assets.Refresh();
        }
    }

    /// <summary>
    /// Selects a compatible asset. No asset resource is loaded.
    /// </summary>
    public void SelectAsset(AssetItem asset)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if (!Matches(asset))
            throw new ArgumentException("The asset is incompatible with this reference.", nameof(asset));
        ReferenceId = asset.Id;
    }

    /// <summary>
    /// Clears an optional reference.
    /// </summary>
    public void ClearReference()
    {
        if (AllowClear)
            ReferenceId = null;
    }

    /// <summary>
    /// Opens the shared asset picker in the owning workspace.
    /// </summary>
    public void Browse()
    {
        Workspace? owner = Workspace;
        if (owner is null || ActiveDialog is not null || !IsAvailable() || !owner.IsInActiveScope(this))
            return;
        var dialog = new AssetPickerDialog();
        dialog.Assets.Filter = Matches;
        dialog.Assets.Source = Source;
        for (int i = 0; i < dialog.Assets.Items.Count; i++)
            if (((AssetItem)dialog.Assets.Items[i].Value!).Id == ReferenceId)
            {
                dialog.Assets.SelectedIndex = i;
                break;
            }

        ConfigureAssetDialog?.Invoke(dialog);
        ActiveDialog = dialog;
        dialog.Closed += (_, _) =>
        {
            if (!ReferenceEquals(ActiveDialog, dialog))
                return;
            ActiveDialog = null;
            if (dialog.Result != DialogResult.OK || Workspace != owner || !IsAvailable() || dialog.SelectedAsset is not AssetItem selected)
                return;
            foreach (AssetItem asset in Source)
                if (asset.Id == selected.Id && Matches(asset))
                {
                    SelectAsset(asset);
                    break;
                }
        };
        try
        {
            _ = owner.ShowDialog(dialog);
        }
        catch
        {
            if (ReferenceEquals(ActiveDialog, dialog))
                ActiveDialog = null;
            throw;
        }
    }

    /// <summary>
    /// Raises the reference change notification.
    /// </summary>
    protected virtual void OnReferenceChanged() => ReferenceChanged?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        AssetPickerDialog? dialog = ActiveDialog;
        ActiveDialog = null;
        dialog?.Close();
        base.OnDetached();
    }
}

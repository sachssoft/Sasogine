using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A selectable asset list with visible-only cached previews and shared TiledPanel geometry.
/// </summary>
public sealed partial class AssetView : ListBox
{
    /// <summary>Caches notifications for changes to the asset predicate.</summary>
    private static readonly PropertyChangedEventArgs FilterArgs = new(nameof(Filter));

    /// <summary>Caches notifications for changes to the text filter.</summary>
    private static readonly PropertyChangedEventArgs FilterTextArgs = new(nameof(FilterText));

    /// <summary>Caches notifications for changes to the selected asset.</summary>
    private static readonly PropertyChangedEventArgs SelectedAssetArgs = new(nameof(SelectedAsset));

    /// <summary>Caches notifications for changes to the asset source.</summary>
    private static readonly PropertyChangedEventArgs SourceArgs = new(nameof(Source));

    /// <summary>Caches notifications for changes to tile spacing.</summary>
    private static readonly PropertyChangedEventArgs SpacingArgs = new(nameof(Spacing));

    /// <summary>Caches notifications for changes to tile dimensions.</summary>
    private static readonly PropertyChangedEventArgs TileSizeArgs = new(nameof(TileSize));

    /// <summary>Caches notifications for changes to asset presentation mode.</summary>
    private static readonly PropertyChangedEventArgs ViewModeArgs = new(nameof(ViewMode));

    /// <summary>Stores the pressed asset until dragging begins or interaction is cancelled.</summary>
    private AssetItem? _dragCandidate;

    /// <summary>Stores the application-provided snapshot of available asset metadata.</summary>
    private IReadOnlyList<AssetItem> _source = Array.Empty<AssetItem>();

    /// <summary>Stores an optional application-defined asset predicate.</summary>
    private Predicate<AssetItem>? _filter;

    /// <summary>Stores the styled choice between tiled and row presentation.</summary>
    private StyleProperty<AssetViewMode> _viewMode = new(AssetViewMode.Tiles);

    /// <summary>Stores the styled logical dimensions of each asset tile.</summary>
    private StyleProperty<Size2> _tileSize = new(new Size2(132, 132));

    /// <summary>Stores the styled gap between adjacent asset tiles.</summary>
    private StyleProperty<float> _spacing = new(8f);

    /// <summary>Identifies the pointer associated with the pressed asset.</summary>
    private ControlPointer _dragPointer;

    /// <summary>Identifies the source position associated with the pressed asset.</summary>
    private int _dragIndex = -1;

    /// <summary>Stores the original pointer position used to recognize asset dragging.</summary>
    private Vector2 _dragStart;

    /// <summary>Stores the case-insensitive text filter.</summary>
    private string _filterText = string.Empty;

    /// <summary>
    /// Creates a selectable asset view with shared list interaction.
    /// </summary>
    public AssetView() => SelectionChanged += (_, _) => NotifyPropertyChanged(SelectedAssetArgs);

    /// <inheritdoc/>
    protected override string DefaultStyleName => "AssetView";

    /// <summary>
    /// Gets or sets the metadata snapshot. Call Refresh after changing an existing source collection.
    /// This filtered metadata mode cannot be combined with the inherited ItemsSource.
    /// </summary>
    public IReadOnlyList<AssetItem> Source
    {
        get => _source;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, _source))
                return;
            VerifyMetadataSource();
            if (SetNotify(ref _source, value, SourceArgs))
                Refresh();
        }
    }

    /// <summary>
    /// Gets or sets a case-insensitive name, identifier or kind filter.
    /// </summary>
    public string FilterText
    {
        get => _filterText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value == _filterText)
                return;
            VerifyMetadataSource();
            if (SetNotify(ref _filterText, value, FilterTextArgs))
                Refresh();
        }
    }

    /// <summary>
    /// Gets or sets an optional application or reference-type predicate.
    /// </summary>
    public Predicate<AssetItem>? Filter
    {
        get => _filter;
        set
        {
            if (Equals(_filter, value))
                return;
            VerifyMetadataSource();
            if (SetNotify(ref _filter, value, FilterArgs))
                Refresh();
        }
    }

    /// <summary>
    /// Gets the primary selected asset.
    /// </summary>
    public AssetItem? SelectedAsset => SelectedItem?.Value as AssetItem;

    /// <inheritdoc/>
    protected override float ItemSpacing => ViewMode == AssetViewMode.Tiles ? Spacing : 0;

    /// <inheritdoc/>
    protected override float ItemExtent => ViewMode == AssetViewMode.Tiles ? TileSize.Height : MathF.Max(40, ItemHeight);

    /// <summary>
    /// Gets or sets the TileSize; a local assignment overrides the central style.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Size2 TileSize
    {
        get => _tileSize.Value;
        set
        {
            ValidateTileSize(value);
            if (_tileSize.SetLocal(value))
                NotifyPropertyChanged(TileSizeArgs);
        }
    }

    /// <summary>
    /// Gets or sets the Spacing; a local assignment overrides the central style.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Unit = "px")]
    public float Spacing
    {
        get => _spacing.Value;
        set
        {
            ValidateSpacing(value);
            if (_spacing.SetLocal(value))
                NotifyPropertyChanged(SpacingArgs);
        }
    }

    /// <summary>
    /// Gets or sets the ViewMode; a local assignment overrides the central style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public AssetViewMode ViewMode
    {
        get => _viewMode.Value;
        set
        {
            ValidateViewMode(value);
            if (_viewMode.SetLocal(value))
                NotifyPropertyChanged(ViewModeArgs);
        }
    }

    /// <summary>
    /// Rebuilds the filtered metadata list, preserving the primary selection by identifier.
    /// </summary>
    public void Refresh()
    {
        VerifyMetadataSource();
        string? selected = SelectedAsset?.Id;
        SelectedIndex = -1;
        Items.Clear();
        foreach (AssetItem asset in Source)
        {
            if (Filter is not null && !Filter(asset))
                continue;
            if (FilterText.Length > 0 && !asset.Name.Contains(FilterText, StringComparison.OrdinalIgnoreCase) && !asset.Id.Contains(FilterText, StringComparison.OrdinalIgnoreCase) && !asset.Kind.Contains(FilterText, StringComparison.OrdinalIgnoreCase))
                continue;
            Items.Add(new SelectorItem(asset.Name, asset));
        }

        for (int i = 0; i < Items.Count; i++)
            if (Items[i].Value is AssetItem asset && asset.Id == selected)
            {
                SelectedIndex = i;
                break;
            }
    }

    /// <summary>Rejects metadata mutations while the inherited list uses a separate data source.</summary>
    private void VerifyMetadataSource()
    {
        VerifyTreeMutation();
        if (ItemsSource is not null)
            throw new InvalidOperationException("Asset metadata filtering requires Source rather than ItemsSource.");
    }

    /// <summary>Checks that a drag still represents the same enabled entry in this view.</summary>
    /// <param name="index">The source index at the beginning of the gesture.</param>
    /// <param name="asset">The original asset payload.</param>
    /// <returns>Whether the entry remains available for dragging.</returns>
    internal bool IsCurrentAsset(int index, AssetItem asset) => (uint)index < (uint)Items.Count &&
        Items[index].IsEnabled && ReferenceEquals(Items[index].Value, asset);

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type == ControlInputEventType.PointerDown && input.Button == Sachssoft.Engine.Input.MouseButton.Left)
        {
            _dragStart = input.Position;
            _dragPointer = input.Pointer;
            _dragIndex = GetItemIndexAt(input.Position);
            _dragCandidate = _dragIndex >= 0 && Items[_dragIndex].IsEnabled ? Items[_dragIndex].Value as AssetItem : null;
        }

        base.OnInput(context, args);
        if (input.Type == ControlInputEventType.PointerMove && input.Pointer == _dragPointer &&
            _dragCandidate is AssetItem asset && IsCurrentAsset(_dragIndex, asset) && !IsSwiping &&
            Workspace is { } workspace && workspace.GetCapturedControl(input.Pointer) is { } capture &&
            (ReferenceEquals(capture, this) || ItemsPresenter?.IndexFromContainer(capture) == _dragIndex) &&
            Vector2.DistanceSquared(_dragStart, input.Position) >= 36 &&
            (input.PointerKind != ControlPointerKind.Touch || MathF.Abs(input.Position.X - _dragStart.X) > MathF.Abs(input.Position.Y - _dragStart.Y)))
        {
            int index = _dragIndex;
            if (input.PointerKind == ControlPointerKind.Touch)
                SelectedIndex = index;
            if (IsCurrentAsset(index, asset) && IsAvailable(true))
                workspace.AssetDragging.Begin(this, index, asset, input.Pointer, input.Position);
            _dragCandidate = null;
            args.Handled = true;
        }
        else if (input.Pointer == _dragPointer && (input.Type is ControlInputEventType.PointerUp or ControlInputEventType.PointerCancel))
            _dragCandidate = null;
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        _dragCandidate = null;
        base.OnInteractionCancelled();
    }

    /// <summary>Validates tile dimensions before they enter the layout pipeline.</summary>
    /// <param name="value">The preferred logical tile size.</param>
    private static void ValidateTileSize(Size2 value)
    {
        if (!float.IsFinite(value.Width) || !float.IsFinite(value.Height) || value.Width <= 0 || value.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Validates the gap between adjacent tiles.</summary>
    /// <param name="value">The logical tile spacing.</param>
    private static void ValidateSpacing(float value)
    {
        if (!float.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Rejects undefined presentation modes.</summary>
    /// <param name="value">The asset presentation mode.</param>
    private static void ValidateViewMode(AssetViewMode value)
    {
        if (value is not (AssetViewMode.Tiles or AssetViewMode.List))
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <inheritdoc/>
    protected override int GetColumnCount(float width) => ViewMode == AssetViewMode.List
        ? 1 : TiledPanel.CalculateColumns(width, TileSize.Width, Spacing, 0, Items.Count);

    /// <inheritdoc/>
    protected override float GetItemWidth(float width) => ViewMode == AssetViewMode.List ? width : MathF.Min(width, TileSize.Width);

    /// <inheritdoc/>
    protected override float MeasureItems(IFont font) => ViewMode == AssetViewMode.Tiles ? TileSize.Width * 3 + Spacing * 2 : 260;

    /// <inheritdoc/>
    protected override VirtualizingPanel CreateDefaultItemsPanel() => ViewMode == AssetViewMode.List
        ? base.CreateDefaultItemsPanel()
        : new VirtualAdaptiveTilePanel { PreferredTileSize = TileSize, Spacing = Spacing };

    /// <inheritdoc/>
    protected override IRecyclingItemTemplate CreateDefaultItemTemplate() => new RecyclingItemTemplate<AssetViewItem>(() => new AssetViewItem(this));

    /// <inheritdoc/>
    protected override string GetDefaultItemText(object? item) => item is AssetItem asset ? asset.Name : base.GetDefaultItemText(item);

    /// <summary>Gets the caption shown for non-asset data in a template slot.</summary>
    /// <param name="item">The source item.</param>
    /// <returns>The item caption.</returns>
    internal string CaptionForAssetData(object? item) => GetItemCaption(item);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName is nameof(Items) or nameof(ItemsSource) or nameof(ViewMode))
            _dragCandidate = null;
        if (ItemsPresenter is not null && ItemsPanel is null && notification.PropertyName is nameof(ViewMode) or nameof(TileSize) or nameof(Spacing))
            OnItemPresentationChanged();
        base.OnPropertyChanged(notification);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        if (ItemsPresenter is { } presenter)
        {
            foreach (Control item in presenter.ItemsPanelRoot.Children)
            {
                object? data = item.DataContext is SelectorItem selector ? selector.Value : item.DataContext;
                if (data is AssetItem asset)
                    asset.RequestPreview();
            }
            return;
        }
        GetVisibleRange(out int first, out int last);
        // Loading never occurs in Draw. Each entry caches success, absence or failure.
        for (int i = first; i < last; i++)
            if (Items[i].Value is AssetItem asset)
                asset.RequestPreview();
    }

    /// <inheritdoc/>
    protected override void DrawItem(ControlDrawContext context, int index, Bounds2 row, IFont font)
    {
        if (Items[index].Value is not AssetItem asset)
        {
            base.DrawItem(context, index, row, font);
            return;
        }

        DrawAssetPresentation(context, row, asset, font);
    }

    /// <summary>Draws an asset preview for either the direct or the templated presentation path.</summary>
    /// <param name="context">The active drawing context.</param>
    /// <param name="row">The local item bounds.</param>
    /// <param name="asset">The displayed asset.</param>
    /// <param name="font">The resolved caption font.</param>
    internal void DrawAssetPresentation(ControlDrawContext context, Bounds2 row, AssetItem asset, IFont font)
    {
        using var clip = context.PushClipScope(row);
        bool tiles = ViewMode == AssetViewMode.Tiles;
        var image = tiles ? new Bounds2(row.X + 8, row.Y + 6, MathF.Max(0, row.Width - 16), MathF.Max(0, row.Height - 50)) : new Bounds2(row.X + 5, row.Y + 4, MathF.Max(0, row.Height - 8), MathF.Max(0, row.Height - 8));
        context.FillRectangle(image, new Color(35, 42, 55));
        if (image.Width > 0 && image.Height > 0 && asset.Preview is AssetPreview preview && !preview.Texture.IsDisposed)
        {
            float scale = MathF.Min(image.Width / preview.Source.Width, image.Height / preview.Source.Height);
            float w = preview.Source.Width * scale, h = preview.Source.Height * scale;
            context.DrawTexture(preview.Texture, preview.Source, new Bounds2(image.X + (image.Width - w) / 2, image.Y + (image.Height - h) / 2, w, h), Color.White);
        }
        else
            context.DrawText(font, asset.PreviewError is null ? "?" : "!", new Vector2(image.X + 8, image.Y + 4), Foreground);
        float x = tiles ? row.X + 8 : image.Right + 8;
        float y = tiles ? row.Bottom - 42 : row.Y + (row.Height - font.Measure(asset.Name).Height) / 2;
        context.DrawText(font, asset.Name, new Vector2(x, y), IsEnabled ? Foreground : DisabledForeground);
        if (tiles)
            context.DrawText(font, asset.Kind, new Vector2(x, row.Bottom - 22), DisabledForeground);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(TileSize):
                    Size2 tileSize = Converters.Convert<Size2>("Size2", entry.Value);
                    ValidateTileSize(tileSize);
                    if (_tileSize.Apply(tileSize))
                        NotifyPropertyChanged(TileSizeArgs);
                    break;
                case nameof(Spacing):
                    float spacing = Converters.Convert<float>("Single", entry.Value);
                    ValidateSpacing(spacing);
                    if (_spacing.Apply(spacing))
                        NotifyPropertyChanged(SpacingArgs);
                    break;
                case nameof(ViewMode):
                    AssetViewMode viewMode = Converters.Convert<AssetViewMode>("AssetViewMode", entry.Value);
                    ValidateViewMode(viewMode);
                    if (_viewMode.Apply(viewMode))
                        NotifyPropertyChanged(ViewModeArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(TileSize) => _tileSize.HasLocalValue,
        nameof(Spacing) => _spacing.HasLocalValue,
        nameof(ViewMode) => _viewMode.HasLocalValue,
        _ => base.IsStyleLocal(property)};

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(TileSize):
                if (_tileSize.ClearLocal())
                    NotifyPropertyChanged(TileSizeArgs);
                return;
            case nameof(Spacing):
                if (_spacing.ClearLocal())
                    NotifyPropertyChanged(SpacingArgs);
                return;
            case nameof(ViewMode):
                if (_viewMode.ClearLocal())
                    NotifyPropertyChanged(ViewModeArgs);
                return;
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        if (_tileSize.BeginStyle(new Size2(132, 132)))
            NotifyPropertyChanged(TileSizeArgs);
        if (_spacing.BeginStyle(8f))
            NotifyPropertyChanged(SpacingArgs);
        if (_viewMode.BeginStyle(AssetViewMode.Tiles))
            NotifyPropertyChanged(ViewModeArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_tileSize.CommitStyle())
            NotifyPropertyChanged(TileSizeArgs);
        if (_spacing.CommitStyle())
            NotifyPropertyChanged(SpacingArgs);
        if (_viewMode.CommitStyle())
            NotifyPropertyChanged(ViewModeArgs);
    }
}

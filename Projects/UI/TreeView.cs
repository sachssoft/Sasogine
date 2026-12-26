using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Expandable tree with explicit item identities, two scrollbars, keyboard navigation and row activation.
/// </summary>
public partial class TreeView : ContainerControl
{
    /// <summary>Identifies changes to Command.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CommandChangedArgs = new(nameof(Command));

    /// <summary>Identifies changes to CommandParameter.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CommandParameterChangedArgs = new(nameof(CommandParameter));

    /// <summary>Identifies changes to ItemsSource.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DataItemsSourceChangedArgs = new(nameof(ItemsSource));

    /// <summary>Identifies changes to Indent.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IndentChangedArgs = new(nameof(Indent));

    /// <summary>Identifies changes to ItemHeight.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ItemHeightChangedArgs = new(nameof(ItemHeight));

    /// <summary>Identifies changes to the items collection.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ItemsCollectionArgs = new(nameof(Items));

    /// <summary>Identifies changes to NodeContentTemplate.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NodeContentTemplateArgs = new(nameof(NodeContentTemplate));

    /// <summary>Identifies changes to ScrollBarThickness.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ScrollBarThicknessChangedArgs = new(nameof(ScrollBarThickness));

    /// <summary>Identifies changes to the stored selected item.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SelectedItemStorageArgs = new(nameof(SelectedItem));

    /// <summary>Tracks node identities encountered during tree traversal and event subscription.</summary>
    private readonly HashSet<TreeViewItem> _seen = new();

    /// <summary>Stores the flattened visible tree rows.</summary>
    private readonly List<TreeViewRow> _rows = new();

    /// <summary>Stores pending nodes and inherited state for iterative tree traversal.</summary>
    private readonly Stack<(TreeViewItem Item, TreeViewItem? Parent, int Depth, bool Visible, bool Enabled)> _walk = new();

    /// <summary>Stores the arranged bounds of the visible row area.</summary>
    private Bounds2 _viewport;

    /// <summary>Tracks changes to the selected node identity.</summary>
    private ChangeTracker<TreeViewItem?> _selected;

    /// <summary>Tracks changes to the effective row height.</summary>
    private ChangeTracker<float> _height;

    /// <summary>Tracks changes to the effective indentation.</summary>
    private ChangeTracker<float> _indent;

    /// <summary>Stores the layout context used to measure node presenters.</summary>
    private ControlLayoutContext? _nodeLayout;

    /// <summary>Stores the lazily created item collection owned by this control.</summary>
    private ElementCollection<TreeViewItem>? _ownedItems;

    /// <summary>Stores the font resolved during measurement.</summary>
    private IFont? _font;

    /// <summary>Caches the read-only view of the projected collection.</summary>
    private IList<TreeViewItem>? _readOnlyItems;

    /// <summary>Stores the recyclable template for visible node content.</summary>
    private IRecyclingItemTemplate? _nodeContentTemplate;

    /// <summary>Stores the factory for creating tree nodes from application data.</summary>
    private ITemplate<object?, TreeViewItem>? _dataTemplate;

    /// <summary>Stores the lazily initialized projection of the external items source.</summary>
    private ItemsProjection<TreeViewItem>? _dataItems;

    /// <summary>Stores the styled or locally assigned command.</summary>
    private StyleProperty<System.Windows.Input.ICommand?> _styleCommand = new(null);

    /// <summary>Stores the styled or locally assigned indent.</summary>
    private StyleProperty<float> _styleIndent = new(20f);

    /// <summary>Stores the styled or locally assigned item height.</summary>
    private StyleProperty<float> _styleItemHeight = new(30f);

    /// <summary>Stores the styled or locally assigned scroll bar thickness.</summary>
    private StyleProperty<float> _styleScrollBarThickness = new(20f);

    /// <summary>Stores the styled or locally assigned command parameter.</summary>
    private StyleProperty<object?> _styleCommandParameter = new(null);

    /// <summary>Stores the locally selected node identity.</summary>
    private TreeViewItem? _storedSelectedItem = null;

    /// <summary>Stores the pool of recyclable node content presenters.</summary>
    private ViewportTemplatePool? _nodePool;

    /// <summary>Indicates that the selected row must be brought into view.</summary>
    private bool _ensureVisible;

    /// <summary>Indicates that the flattened tree rows must be rebuilt.</summary>
    private bool _treeDirty = true;

    /// <summary>Stores the horizontal content extent.</summary>
    private float _extent;

    /// <summary>
    /// Occurs after selection changes.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Occurs after expansion changes through this control.
    /// </summary>
    public event EventHandler? ExpansionChanged;

    /// <summary>
    /// Occurs after an enabled row is activated.
    /// </summary>
    public event EventHandler? ItemActivated;

    /// <summary>
    /// Creates a tree.
    /// </summary>
    public TreeView() : base()
    {
        HorizontalScrollBar = new()
        {
            Orientation = Orientation.Horizontal
        };
        VerticalScrollBar = new()
        {
            Orientation = Orientation.Vertical
        };
        base.Add(HorizontalScrollBar);
        base.Add(VerticalScrollBar);
        HorizontalScrollBar.PropertyChanged += OnNodeScrollChanged;
        VerticalScrollBar.PropertyChanged += OnNodeScrollChanged;
    }

    /// <summary>Gets or sets the recyclable visual template for the visible content of each node.</summary>
    /// <remarks>The data context is the node value, or the node itself if no value is supplied. Expansion and icons remain owned by the tree.</remarks>
    public IRecyclingItemTemplate? NodeContentTemplate
    {
        get => _nodeContentTemplate;
        set => SetNotify(ref _nodeContentTemplate, value, NodeContentTemplateArgs);
    }

    /// <summary>Gets the lazily initialized tree data projection.</summary>
    private ItemsProjection<TreeViewItem> Projection => _dataItems ??= new ItemsProjection<TreeViewItem>(InvalidateMeasure);

    /// <summary>Gets or sets the observable data source for the displayed items.</summary>
    public System.Collections.IEnumerable? ItemsSource
    {
        get => _dataItems?.Source;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataItems?.Source, value))
                return;
            Projection.SetSource(value, Items.Count != 0);
            if (Workspace is not null)
                Projection.Attach();
            CollectionChanged(DataItemsSourceChangedArgs);
        }
    }

    /// <summary>Gets or sets the factory used to present an entry from the data source.</summary>
    public ITemplate<object?, TreeViewItem>? NodeTemplate
    {
        get => _dataTemplate;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataTemplate, value))
                return;
            _dataTemplate = value;
            Projection.Refresh(recreate: true);
        }
    }

    /// <summary>
    /// Gets root items.
    /// </summary>
    public IList<TreeViewItem> Items => _dataItems?.OwnsItems == true
        ? _readOnlyItems ??= new System.Collections.ObjectModel.ReadOnlyCollection<TreeViewItem>(ConfigItems)
        : ConfigItems;

    /// <summary>
    /// Gets or sets selection by item identity.
    /// </summary>
    public TreeViewItem? SelectedItem
    {
        get => ConfigSelectedItem;
        set
        {
            ConfigSelectedItem = value;
            _ensureVisible = true;
            Notify();
        }
    }

    /// <summary>
    /// Gets the count of visible rows.
    /// </summary>
    public int VisibleCount => _rows.Count;

    /// <summary>
    /// Gets the independent horizontal scrollbar.
    /// </summary>
    public ScrollBar HorizontalScrollBar
    {
        get;
    }

    /// <summary>
    /// Gets the independent vertical scrollbar.
    /// </summary>
    public ScrollBar VerticalScrollBar
    {
        get;
    }

    /// <summary>
    /// Gets the row viewport.
    /// </summary>
    public Bounds2 ViewportBounds => _viewport;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "TreeView";

    /// <summary>Gets the row height committed during preparation.</summary>
    private float RowHeight => _height.NewValue;

    /// <summary>Gets the indentation committed during preparation.</summary>
    private float EffectiveIndent => _indent.NewValue;

    /// <summary>Gets or sets the resolved scroll bar thickness through its style storage.</summary>
    internal float ConfigScrollBarThickness
    {
        get => _styleScrollBarThickness.Value;
        set
        {
            if (_styleScrollBarThickness.SetLocal(value))
                NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the scrollbar thickness in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float ScrollBarThickness
    {
        get => ConfigScrollBarThickness;
        set => ConfigScrollBarThickness = value;
    }

    /// <summary>Gets or sets the resolved item height through its style storage.</summary>
    internal float ConfigItemHeight
    {
        get => _styleItemHeight.Value;
        set
        {
            if (_styleItemHeight.SetLocal(value))
                NotifyPropertyChanged(ItemHeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the row height in logical UI units; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ItemHeight
    {
        get => ConfigItemHeight;
        set => ConfigItemHeight = value;
    }

    /// <summary>Gets or sets the resolved command through its style storage.</summary>
    internal System.Windows.Input.ICommand? ConfigCommand
    {
        get => _styleCommand.Value;
        set
        {
            if (_styleCommand.SetLocal(value))
                NotifyPropertyChanged(CommandChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the command invoked when a tree node is activated; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public System.Windows.Input.ICommand? Command
    {
        get => ConfigCommand;
        set => ConfigCommand = value;
    }

    /// <summary>Gets or sets the resolved command parameter through its style storage.</summary>
    internal object? ConfigCommandParameter
    {
        get => _styleCommandParameter.Value;
        set
        {
            if (_styleCommandParameter.SetLocal(value))
                NotifyPropertyChanged(CommandParameterChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the activation command parameter; null uses the selected node.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public object? CommandParameter
    {
        get => ConfigCommandParameter;
        set => ConfigCommandParameter = value;
    }

    /// <summary>Gets or sets the resolved indent through its style storage.</summary>
    internal float ConfigIndent
    {
        get => _styleIndent.Value;
        set
        {
            if (_styleIndent.SetLocal(value))
                NotifyPropertyChanged(IndentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative indentation per tree level in logical UI units.
    /// Defaults to 20; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Indent
    {
        get => ConfigIndent;
        set => ConfigIndent = value;
    }

    /// <summary>Gets the lazily initialized collection owned by this control.</summary>
    internal IList<TreeViewItem> ConfigItems => _ownedItems ??= new(this, ItemsCollectionArgs);

    /// <summary>Gets or sets the stored selected node and notifies when its identity changes.</summary>
    internal TreeViewItem? ConfigSelectedItem
    {
        get => _storedSelectedItem;
        set => SetNotify(ref _storedSelectedItem, value, SelectedItemStorageArgs);
    }

    /// <summary>Schedules synchronization of a source that does not notify collection changes.</summary>
    public void RefreshItems() => _dataItems?.Refresh();

    /// <inheritdoc/>
    protected override void OnAttached()
    {
        base.OnAttached();
        _dataItems?.Attach();
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _dataItems?.Detach();
        foreach (TreeViewItem item in _seen)
            item.PropertyChanged -= OnNodeChanged;
        _treeDirty = true;
        base.OnDetached();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(Items))
            _treeDirty = true;
        base.OnPropertyChanged(notification);
    }

    /// <summary>Invalidates the flattened rows after node, expansion or child collection changes.</summary>
    /// <param name="sender">The changed node.</param>
    /// <param name="notification">The changed property.</param>
    private void OnNodeChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs notification)
    {
        _treeDirty = true;
        _nodePool?.InvalidateBindings();
        InvalidateMeasure();
    }

    /// <summary>Creates an item presentation for one source entry.</summary>
    /// <param name="item">The source entry.</param>
    /// <returns>The presentation added to the existing items collection.</returns>
    private TreeViewItem CreateDataItem(object? item)
    {
        return NodeTemplate is null ? item as TreeViewItem ?? new TreeViewItem { Text = item?.ToString() ?? string.Empty, Value = item }
            : NodeTemplate.Create(item);
    }

    /// <summary>
    /// Gets one currently visible item.
    /// </summary>
    /// <param name="index">The zero-based index of the visible row.</param>
    /// <returns>The item at the specified visible row.</returns>
    public TreeViewItem GetVisibleItem(int index) => _rows[index].Item;

    /// <summary>Raises selection notifications when the effective selection changes.</summary>
    private void Notify()
    {
        bool ready = _selected.WasEnsured;
        if (_selected.EnsureChange(SelectedItem))
        {
            _ensureVisible = true;
            if (ready)
                SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Changes expansion and requests selection visibility.
    /// </summary>
    /// <param name="item">The node whose expansion state is changed.</param>
    /// <param name="expanded">Whether the node should display its children.</param>
    public void SetExpanded(TreeViewItem item, bool expanded)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.IsExpanded == expanded)
            return;
        item.IsExpanded = expanded;
        _ensureVisible = true;
        ExpansionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        _dataItems?.Synchronize(ConfigItems, CreateDataItem);
        _height.EnsureChange(ConfigItemHeight);
        _indent.EnsureChange(ConfigIndent);
        if (!float.IsFinite(RowHeight) || RowHeight <= 0 || !float.IsFinite(EffectiveIndent) || EffectiveIndent < 0)
            throw new InvalidOperationException("Invalid tree row size.");
        if (_treeDirty)
        {
            foreach (TreeViewItem item in _seen)
                item.PropertyChanged -= OnNodeChanged;
            _rows.Clear();
            _seen.Clear();
            _walk.Clear();
            for (int i = Items.Count - 1; i >= 0; i--)
                _walk.Push((Items[i], null, 0, true, true));
            while (_walk.Count > 0)
            {
                var entry = _walk.Pop();
                var item = entry.Item ?? throw new InvalidOperationException("Null tree item.");
                if (!_seen.Add(item))
                    throw new InvalidOperationException("Tree items must have one owner and cannot form cycles.");
                bool enabled = entry.Enabled && item.IsEnabled;
                if (entry.Visible)
                    _rows.Add(new TreeViewRow(item, entry.Parent, entry.Depth, enabled));
                for (int i = item.Items.Count - 1; i >= 0; i--)
                    _walk.Push((item.Items[i], item, checked(entry.Depth + 1), entry.Visible && item.IsExpanded, enabled));
            }

            if (Workspace is not null)
                foreach (TreeViewItem item in _seen)
                    item.PropertyChanged += OnNodeChanged;
            _treeDirty = false;
        }

        if (SelectedItem is not null)
        {
            int index = _rows.FindIndex(row => ReferenceEquals(row.Item, SelectedItem));
            if (index < 0)
            {
                TreeViewItem? current = SelectedItem;
                while (current is not null && !_rows.Exists(row => ReferenceEquals(row.Item, current)))
                {
                    TreeViewItem? parent = null;
                    foreach (var node in _seen)
                        if (node.Items.Contains(current))
                        {
                            parent = node;
                            break;
                        }

                    current = parent;
                }

                ConfigSelectedItem = current;
            }
            else if (!_rows[index].IsEnabled)
                ConfigSelectedItem = null;
            if (ConfigSelectedItem is TreeViewItem chosen && _rows.Exists(row => ReferenceEquals(row.Item, chosen) && !row.IsEnabled))
                ConfigSelectedItem = null;
        }

        Notify();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _nodeLayout = context;
        _font = GetFont(context);
        _extent = 0;
        foreach (var row in _rows)
            _extent = MathF.Max(_extent, row.Depth * EffectiveIndent + 28 + (row.Item.Icon is null ? 0 : 24) + _font.Measure(row.Item.Text).Width);
        HorizontalScrollBar.Measure(context, available);
        VerticalScrollBar.Measure(context, available);
        return new Size2(MathF.Min(available.Width, MathF.Max(160, _extent)), MathF.Min(available.Height, MathF.Max(RowHeight, Math.Min(8, _rows.Count) * RowHeight)));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b)
    {
        float t = ConfigScrollBarThickness;
        if (!float.IsFinite(t) || t <= 0)
            throw new InvalidOperationException("Invalid scrollbar thickness.");
        bool horizontal = false, vertical = false;
        for (int i = 0; i < 3; i++)
        {
            horizontal = _extent > MathF.Max(0, b.Width - (vertical ? t : 0));
            vertical = _rows.Count * (double)RowHeight > MathF.Max(0, b.Height - (horizontal ? t : 0));
        }

        HorizontalScrollBar.IsVisible = horizontal;
        VerticalScrollBar.IsVisible = vertical;
        _viewport = new Bounds2(b.X, b.Y, MathF.Max(0, b.Width - (vertical ? t : 0)), MathF.Max(0, b.Height - (horizontal ? t : 0)));
        HorizontalScrollBar.Maximum = MathF.Max(0, _extent - _viewport.Width);
        HorizontalScrollBar.ViewportSize = _viewport.Width;
        HorizontalScrollBar.SmallChange = 24;
        HorizontalScrollBar.LargeChange = _viewport.Width;
        VerticalScrollBar.Maximum = (float)Math.Max(0, _rows.Count * (double)RowHeight - _viewport.Height);
        VerticalScrollBar.ViewportSize = _viewport.Height;
        VerticalScrollBar.SmallChange = RowHeight;
        VerticalScrollBar.LargeChange = _viewport.Height;
        HorizontalScrollBar.Arrange(new Bounds2(b.X, _viewport.Bottom, _viewport.Width, t), true);
        VerticalScrollBar.Arrange(new Bounds2(_viewport.Right, b.Y, t, _viewport.Height), true);
        if (_ensureVisible)
        {
            _ensureVisible = false;
            int row = _rows.FindIndex(r => ReferenceEquals(r.Item, SelectedItem));
            if (row >= 0)
            {
                float top = row * RowHeight;
                if (top < VerticalScrollBar.Value)
                    VerticalScrollBar.Value = top;
                else if (top + RowHeight > VerticalScrollBar.Value + _viewport.Height)
                    VerticalScrollBar.Value = top + RowHeight - _viewport.Height;
            }
        }
        ArrangeNodeContents();
    }

    /// <inheritdoc/>
    internal override Bounds2 GetChildClip(Control child) =>
        ReferenceEquals(child, HorizontalScrollBar) || ReferenceEquals(child, VerticalScrollBar) ? ContentBounds : _viewport;

    /// <summary>Schedules position updates for templated rows when the viewport scrolls.</summary>
    /// <param name="sender">The scrollbar that moved.</param>
    /// <param name="notification">The changed property.</param>
    private void OnNodeScrollChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs notification)
    {
        if (NodeContentTemplate is not null && notification.PropertyName == nameof(ScrollBar.Value))
            InvalidateArrange();
    }

    /// <summary>Recycles visible row contents while the tree retains indentation and expansion state.</summary>
    private void ArrangeNodeContents()
    {
        if (NodeContentTemplate is not { } template)
        {
            _nodePool?.Clear();
            _nodePool = null;
            return;
        }

        if (_nodeLayout is not { } layout)
            return;

        float height = RowHeight;
        float offset = VerticalScrollBar.Value;
        int count = _viewport.Height <= 0 ? 0 : (int)Math.Min(_rows.Count, Math.Ceiling((double)_viewport.Height / height) + 1);
        int first = (int)Math.Clamp(Math.Floor((double)offset / height), 0, _rows.Count - count);
        var pool = _nodePool ??= new ViewportTemplatePool(this);
        pool.Resize(count, template);
        for (int index = first; index < first + count; index++)
        {
            var row = _rows[index];
            float x = _viewport.X + row.Depth * EffectiveIndent + 24 + (row.Item.Icon is null ? 0 : 24) - HorizontalScrollBar.Value;
            var bounds = new Bounds2(x, _viewport.Y + index * height - offset, MathF.Max(0, _viewport.Right - x), height);
            pool.Arrange(index, row.Item.Value ?? row.Item, bounds, layout, ReferenceEquals(row.Item, SelectedItem));
        }
    }

    /// <summary>Executes the selected node command when allowed and raises the activation event.</summary>
    private void Activate()
    {
        if (SelectedItem is null)
            return;
        var command = ConfigCommand;
        var parameter = ConfigCommandParameter ?? SelectedItem;
        if (command is not null && !command.CanExecute(parameter))
            return;
        command?.Execute(parameter);
        ItemActivated?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var e = args.Input;
        if (e.Type == ControlInputEventType.PointerWheel)
        {
            var bar = e.Shift ? HorizontalScrollBar : VerticalScrollBar;
            float old = bar.Value;
            bar.Value -= e.WheelDelta / 120f * bar.SmallChange * 3;
            args.Handled = old != bar.Value;
            return;
        }

        if (e.Type == ControlInputEventType.PointerDown && e.Button == MouseButton.Left && Contains(_viewport, e.Position.X, e.Position.Y))
        {
            int index = (int)((e.Position.Y - _viewport.Y + VerticalScrollBar.Value) / RowHeight);
            if (index >= 0 && index < _rows.Count && _rows[index].IsEnabled)
            {
                var row = _rows[index];
                float x = e.Position.X - _viewport.X + HorizontalScrollBar.Value - row.Depth * EffectiveIndent;
                if (x >= 0 && x < 22 && row.Item.Items.Count > 0)
                    SetExpanded(row.Item, !row.Item.IsExpanded);
                else
                    SelectedItem = row.Item;
            }

            args.Handled = true;
            return;
        }

        if (e.Type != ControlInputEventType.KeyDown)
            return;
        int current = _rows.FindIndex(r => ReferenceEquals(r.Item, SelectedItem));
        if (e.Key is Keys.Enter or Keys.Space)
        {
            if (!e.IsRepeat && current >= 0 && _rows[current].IsEnabled)
                Activate();
            args.Handled = true;
            return;
        }

        if (e.Key == Keys.Right && current >= 0 && _rows[current].IsEnabled)
        {
            var row = _rows[current];
            var item = row.Item;
            if (item.Items.Count > 0 && !item.IsExpanded)
                SetExpanded(item, true);
            else
                for (int i = current + 1; i < _rows.Count && _rows[i].Depth > row.Depth; i++)
                    if (ReferenceEquals(_rows[i].Parent, item) && _rows[i].IsEnabled)
                    {
                        SelectedItem = _rows[i].Item;
                        break;
                    }
            args.Handled = true;
            return;
        }

        if (e.Key == Keys.Left && current >= 0 && _rows[current].IsEnabled)
        {
            var row = _rows[current];
            if (row.Item.Items.Count > 0 && row.Item.IsExpanded)
                SetExpanded(row.Item, false);
            else if (row.Parent is not null)
                SelectedItem = row.Parent;
            args.Handled = true;
            return;
        }

        int direction = e.Key is Keys.Up or Keys.PageUp or Keys.End ? -1 : 1;
        int next = e.Key switch
        {
            Keys.Up => current - 1,
            Keys.Down => current + 1,
            Keys.Home => 0,
            Keys.End => _rows.Count - 1,
            Keys.PageUp => current - Math.Max(1, (int)(_viewport.Height / RowHeight)),
            Keys.PageDown => current + Math.Max(1, (int)(_viewport.Height / RowHeight)),
            _ => int.MinValue
        };
        if (next == int.MinValue || _rows.Count == 0)
            return;
        if (current < 0 && e.Key is not (Keys.Home or Keys.End))
            next = direction > 0 ? 0 : _rows.Count - 1;
        next = Math.Clamp(next, 0, _rows.Count - 1);
        while (next >= 0 && next < _rows.Count && !_rows[next].IsEnabled)
            next += direction;
        if (next >= 0 && next < _rows.Count)
            SelectedItem = _rows[next].Item;
        args.Handled = true;
    }

    /// <inheritdoc/>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        CollectSkinStyleBrushes("ListBox", brushes, "Item");
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        var font = GetFont(context);
        var clip = new Bounds2(_viewport.X - Bounds.X, _viewport.Y - Bounds.Y, _viewport.Width, _viewport.Height);
        using (context.PushClipScope(clip))
        {
            int start = Math.Max(0, (int)(VerticalScrollBar.Value / RowHeight)), end = Math.Min(_rows.Count, start + (int)(_viewport.Height / RowHeight) + 2);
            for (int i = start; i < end; i++)
            {
                var row = _rows[i];
                float y = clip.Y + i * RowHeight - VerticalScrollBar.Value;
                var box = new Bounds2(clip.X, y, clip.Width, RowHeight);
                bool selected = ReferenceEquals(row.Item, SelectedItem);
                if (selected)
                {
                    context.FillRectangle(box, new Color(33, 70, 84));
                    context.DrawSkinStylePart("ListBox", "Item", box, "Selected");
                }

                Brush color = IsAvailable() && row.IsEnabled ? ConfigForeground : ConfigDisabledForeground;
                float x = clip.X + row.Depth * EffectiveIndent - HorizontalScrollBar.Value;
                if (row.Item.Items.Count > 0)
                {
                    Vector2 center = new(x + 10, y + RowHeight / 2);
                    float radius = 4;
                    if (row.Item.IsExpanded)
                    {
                        context.DrawLine(center + new Vector2(-radius, -2), center + new Vector2(0, 3), color, 1.5f);
                        context.DrawLine(center + new Vector2(0, 3), center + new Vector2(radius, -2), color, 1.5f);
                    }
                    else
                    {
                        context.DrawLine(center + new Vector2(-2, -radius), center + new Vector2(3, 0), color, 1.5f);
                        context.DrawLine(center + new Vector2(3, 0), center + new Vector2(-2, radius), color, 1.5f);
                    }
                }

                x += 24;
                if (row.Item.Icon is string icon)
                {
                    context.DrawSkinRegion(icon, new Bounds2(x, y + (RowHeight - 20) / 2, 20, 20));
                    x += 24;
                }

                if (NodeContentTemplate is null)
                    context.DrawText(font, row.Item.Text, new Vector2(x, y + (RowHeight - font.Measure(row.Item.Text).Height) / 2), color);
            }
        }
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The style values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(ScrollBarThickness):
                    if (_styleScrollBarThickness.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
                    break;
                case nameof(ItemHeight):
                    if (_styleItemHeight.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ItemHeightChangedArgs);
                    break;
                case nameof(Command):
                    if (_styleCommand.Apply(Converters.Convert<System.Windows.Input.ICommand?>("Command", entry.Value)))
                        NotifyPropertyChanged(CommandChangedArgs);
                    break;
                case nameof(CommandParameter):
                    if (_styleCommandParameter.Apply(Converters.Convert<object?>("CommandParameter", entry.Value)))
                        NotifyPropertyChanged(CommandParameterChangedArgs);
                    break;
                case nameof(Indent):
                    if (_styleIndent.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(IndentChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(ScrollBarThickness):
                return _styleScrollBarThickness.HasLocalValue;
            case nameof(ItemHeight):
                return _styleItemHeight.HasLocalValue;
            case nameof(Command):
                return _styleCommand.HasLocalValue;
            case nameof(CommandParameter):
                return _styleCommandParameter.HasLocalValue;
            case nameof(Indent):
                return _styleIndent.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The style property whose local assignment is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(ScrollBarThickness):
                if (_styleScrollBarThickness.ClearLocal())
                    NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
                return;
            case nameof(ItemHeight):
                if (_styleItemHeight.ClearLocal())
                    NotifyPropertyChanged(ItemHeightChangedArgs);
                return;
            case nameof(Command):
                if (_styleCommand.ClearLocal())
                    NotifyPropertyChanged(CommandChangedArgs);
                return;
            case nameof(CommandParameter):
                if (_styleCommandParameter.ClearLocal())
                    NotifyPropertyChanged(CommandParameterChangedArgs);
                return;
            case nameof(Indent):
                if (_styleIndent.ClearLocal())
                    NotifyPropertyChanged(IndentChangedArgs);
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
        if (_styleScrollBarThickness.BeginStyle(20f))
            NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
        if (_styleItemHeight.BeginStyle(30f))
            NotifyPropertyChanged(ItemHeightChangedArgs);
        if (_styleCommand.BeginStyle(null))
            NotifyPropertyChanged(CommandChangedArgs);
        if (_styleCommandParameter.BeginStyle(null))
            NotifyPropertyChanged(CommandParameterChangedArgs);
        if (_styleIndent.BeginStyle(20f))
            NotifyPropertyChanged(IndentChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleScrollBarThickness.CommitStyle())
            NotifyPropertyChanged(ScrollBarThicknessChangedArgs);
        if (_styleItemHeight.CommitStyle())
            NotifyPropertyChanged(ItemHeightChangedArgs);
        if (_styleCommand.CommitStyle())
            NotifyPropertyChanged(CommandChangedArgs);
        if (_styleCommandParameter.CommitStyle())
            NotifyPropertyChanged(CommandParameterChangedArgs);
        if (_styleIndent.CommitStyle())
            NotifyPropertyChanged(IndentChangedArgs);
    }
}

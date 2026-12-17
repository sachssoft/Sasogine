using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays an ordered set of page dots for carousels, wizards and other paginated content.</summary>
public sealed partial class PageIndicator : ContainerControl
{
    /// <summary>Identifies changes to dot size.</summary>
    private static readonly PropertyChangedEventArgs IndicatorSizeChangedArgs = new(nameof(IndicatorSize));

    /// <summary>Identifies changes to dot spacing.</summary>
    private static readonly PropertyChangedEventArgs IndicatorSpacingChangedArgs = new(nameof(IndicatorSpacing));

    /// <summary>Identifies changes to dot interaction.</summary>
    private static readonly PropertyChangedEventArgs IsInteractiveChangedArgs = new(nameof(IsInteractive));

    /// <summary>Identifies changes to orientation.</summary>
    private static readonly PropertyChangedEventArgs OrientationChangedArgs = new(nameof(Orientation));

    /// <summary>Identifies changes to the number of pages.</summary>
    private static readonly PropertyChangedEventArgs PageCountChangedArgs = new(nameof(PageCount));

    /// <summary>Identifies changes to the selected page.</summary>
    private static readonly PropertyChangedEventArgs SelectedIndexChangedArgs = new(nameof(SelectedIndex));

    /// <summary>Retains the privately managed indicator buttons.</summary>
    private readonly List<PageIndicatorButton> _indicators = new();

    /// <summary>Stores the preferred layout axis.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

    /// <summary>Stores whether indicator input is enabled.</summary>
    private StyleProperty<bool> _styleIsInteractive = new(true);

    /// <summary>Stores the logical indicator size.</summary>
    private StyleProperty<float> _styleIndicatorSize = new(16f);

    /// <summary>Stores the logical gap between indicators.</summary>
    private StyleProperty<float> _styleIndicatorSpacing = new(6f);

    /// <summary>Stores the requested page count.</summary>
    private StyleProperty<int> _stylePageCount = new(0);

    /// <summary>Stores the requested selected index.</summary>
    private StyleProperty<int> _styleSelectedIndex = new(0);

    /// <summary>Stores the last effective selected index reported to listeners.</summary>
    private int _notifiedIndex = -1;

    /// <summary>Occurs when the effective selected page index changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Initializes an empty page indicator.</summary>
    public PageIndicator()
    {
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(PageIndicator);

    /// <summary>Gets or sets the nonnegative number of displayed pages. Defaults to zero.</summary>
    [StyleProperty(Category = "Behavior", Min = 0, Step = 1)]
    public int PageCount
    {
        get => _stylePageCount.Value;
        set
        {
            VerifyTreeMutation();
            ValidateCount(value);
            if (_stylePageCount.SetLocal(value))
            {
                NotifyPropertyChanged(PageCountChangedArgs);
                NotifySelection();
            }
        }
    }

    /// <summary>Gets the effective selected page index or sets the requested index. Minus one clears selection.</summary>
    /// <remarks>Empty indicators report minus one. Indices above the page count are clamped.</remarks>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get => Math.Clamp(_styleSelectedIndex.Value, -1, PageCount - 1);
        set
        {
            VerifyTreeMutation();
            ValidateIndex(value);
            if (_styleSelectedIndex.SetLocal(value))
                NotifySelection();
        }
    }

    /// <summary>Gets or sets whether the indicators are horizontally or vertically arranged.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            VerifyTreeMutation();
            ValidateOrientation(value);
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the positive logical size of each indicator. Defaults to 16.</summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float IndicatorSize
    {
        get => _styleIndicatorSize.Value;
        set
        {
            VerifyTreeMutation();
            ValidateIndicatorSize(value);
            if (_styleIndicatorSize.SetLocal(value))
                NotifyPropertyChanged(IndicatorSizeChangedArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap between indicators. Defaults to 6.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float IndicatorSpacing
    {
        get => _styleIndicatorSpacing.Value;
        set
        {
            VerifyTreeMutation();
            ValidateSpacing(value);
            if (_styleIndicatorSpacing.SetLocal(value))
                NotifyPropertyChanged(IndicatorSpacingChangedArgs);
        }
    }

    /// <summary>Gets or sets whether the dots can receive pointer and keyboard activation. Defaults to true.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsInteractive
    {
        get => _styleIsInteractive.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsInteractive.SetLocal(value))
                NotifyPropertyChanged(IsInteractiveChangedArgs);
        }
    }

    /// <summary>Gets or sets the optional legacy dot style used by an owning carousel.</summary>
    internal string? DotStyleId { get; set; }

    /// <summary>Gets or sets whether the indicator handles navigation keys rather than leaving them to an owning control.</summary>
    internal bool NavigateWithKeyboard { get; set; } = true;

    /// <summary>Updates the page count and requested selection together without an intermediate selection notification.</summary>
    /// <param name="count">The nonnegative number of pages.</param>
    /// <param name="selectedIndex">The requested index, or minus one for no selection.</param>
    public void SetPages(int count, int selectedIndex)
    {
        VerifyTreeMutation();
        ValidateCount(count);
        ValidateIndex(selectedIndex);
        bool countChanged = _stylePageCount.SetLocal(count);
        _styleSelectedIndex.SetLocal(selectedIndex);
        if (countChanged)
            NotifyPropertyChanged(PageCountChangedArgs);
        NotifySelection();
    }

    /// <summary>Gets a realized indicator's bounds in workspace layout coordinates.</summary>
    /// <param name="index">The zero-based page index.</param>
    /// <returns>The indicator bounds, or empty bounds before that page is realized.</returns>
    public Bounds2 GetIndicatorBounds(int index)
    {
        if ((uint)index >= (uint)PageCount)
            throw new ArgumentOutOfRangeException(nameof(index));
        return index < _indicators.Count ? _indicators[index].Bounds : Bounds2.Zero;
    }

    /// <summary>Rejects arbitrary children because indicator buttons are created from PageCount.</summary>
    /// <param name="child">The unsupported external child.</param>
    public override void Add(Control child) => throw new InvalidOperationException("Set PageCount to create page indicators.");

    /// <summary>Rejects direct child removal because indicators are owned by the page count.</summary>
    /// <param name="child">The unsupported child removal.</param>
    public override void Remove(Control child) => throw new InvalidOperationException("Set PageCount to remove page indicators.");

    /// <summary>Clears the page count and selection.</summary>
    public override void Clear() => SetPages(0, -1);

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        if (!IsVisible)
            return;

        while (_indicators.Count > PageCount)
        {
            int last = _indicators.Count - 1;
            base.Remove(_indicators[last]);
            _indicators.RemoveAt(last);
        }

        while (_indicators.Count < PageCount)
        {
            int index = _indicators.Count;
            var button = new PageIndicatorButton();
            if (DotStyleId is string style)
                button.StyleId = style;
            button.Clicked += (_, _) =>
            {
                if (IsInteractive && index < PageCount)
                    SelectedIndex = index;
            };
            _indicators.Add(button);
            base.Add(button);
        }

        for (int i = 0; i < _indicators.Count; i++)
        {
            PageIndicatorButton button = _indicators[i];
            button.Width = button.Height = IndicatorSize;
            button.IsHitTestVisible = button.IsFocusable = IsInteractive;
            button.IsChecked = i == SelectedIndex;
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(SelectedIndex))
        {
            InvalidateVisual();
            return;
        }

        base.OnPropertyChanged(notification);
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (PageCount == 0)
            return Size2.Zero;
        bool horizontal = Orientation == Orientation.Horizontal;
        float main = horizontal ? available.Width : available.Height;
        float cross = horizontal ? available.Height : available.Width;
        float size = MathF.Min(IndicatorSize, cross);
        float natural = (float)Math.Min(float.MaxValue, (double)PageCount * size + (double)(PageCount - 1) * IndicatorSpacing);
        float length = MathF.Min(main, natural);
        GetGeometry(length, cross, out float extent, out _);
        foreach (PageIndicatorButton button in _indicators)
            button.Measure(context, new Size2(extent));
        return horizontal ? new Size2(length, extent) : new Size2(extent, length);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        bool horizontal = Orientation == Orientation.Horizontal;
        float length = horizontal ? bounds.Width : bounds.Height;
        float cross = horizontal ? bounds.Height : bounds.Width;
        GetGeometry(length, cross, out float extent, out float gap);
        float used = PageCount == 0 ? 0 : (float)((double)PageCount * extent + (double)(PageCount - 1) * gap);
        float start = MathF.Max(0, (length - used) / 2);
        float side = MathF.Max(0, (cross - extent) / 2);

        for (int i = 0; i < _indicators.Count; i++)
        {
            float offset = start + i * (extent + gap);
            _indicators[i].Arrange(horizontal ? new Bounds2(bounds.X + offset, bounds.Y + side, extent, extent) :
                new Bounds2(bounds.X + side, bounds.Y + offset, extent, extent), true);
        }
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        if (!NavigateWithKeyboard || !IsInteractive || PageCount == 0 || args.Input.Type != ControlInputEventType.KeyDown)
            return;

        int next = args.Input.Key switch
        {
            Keys.Left or Keys.Up => SelectedIndex < 0 ? PageCount - 1 : Math.Max(0, SelectedIndex - 1),
            Keys.Right or Keys.Down => Math.Min(PageCount - 1, SelectedIndex + 1),
            Keys.Home => 0,
            Keys.End => PageCount - 1,
            _ => -1
        };
        if (next < 0)
            return;
        SelectedIndex = next;
        if (next < _indicators.Count)
            context.Focus(_indicators[next]);
        args.Handled = true;
    }

    /// <summary>Fits dots and gaps within a bounded axis, reducing gaps before shrinking dots.</summary>
    /// <param name="length">The available main-axis length.</param>
    /// <param name="cross">The available cross-axis length.</param>
    /// <param name="extent">The effective square dot size.</param>
    /// <param name="gap">The effective gap.</param>
    private void GetGeometry(float length, float cross, out float extent, out float gap)
    {
        extent = PageCount == 0 ? 0 : MathF.Min(IndicatorSize, MathF.Min(cross, length / PageCount));
        gap = PageCount < 2 ? 0 : MathF.Min(IndicatorSpacing, MathF.Max(0, length - extent * PageCount) / (PageCount - 1));
    }

    /// <summary>Updates the retained checked state and reports effective selection changes.</summary>
    private void NotifySelection()
    {
        int selected = SelectedIndex;
        if (selected == _notifiedIndex)
            return;
        _notifiedIndex = selected;
        for (int i = 0; i < _indicators.Count; i++)
            _indicators[i].IsChecked = i == selected;
        NotifyPropertyChanged(SelectedIndexChangedArgs);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Rejects negative page counts.</summary>
    /// <param name="value">The requested page count.</param>
    private static void ValidateCount(int value)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Rejects selection indices below the empty selection sentinel.</summary>
    /// <param name="value">The requested selection.</param>
    private static void ValidateIndex(int value)
    {
        if (value < -1)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Rejects unsupported layout orientations.</summary>
    /// <param name="value">The desired orientation.</param>
    private static void ValidateOrientation(Orientation value)
    {
        if (value is not (Orientation.Horizontal or Orientation.Vertical))
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Rejects nonpositive or nonfinite indicator sizes.</summary>
    /// <param name="value">The requested logical size.</param>
    private static void ValidateIndicatorSize(float value)
    {
        if (!float.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Rejects negative or nonfinite indicator spacing.</summary>
    /// <param name="value">The requested logical spacing.</param>
    private static void ValidateSpacing(float value)
    {
        if (!float.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        bool countChanged = false, selectionChanged = false;
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(PageCount):
                    int pageCount = Converters.Convert<int>("Int32", entry.Value);
                    ValidateCount(pageCount);
                    countChanged |= _stylePageCount.Apply(pageCount);
                    break;
                case nameof(SelectedIndex):
                    int selectedIndex = Converters.Convert<int>("Int32", entry.Value);
                    ValidateIndex(selectedIndex);
                    selectionChanged |= _styleSelectedIndex.Apply(selectedIndex);
                    break;
                case nameof(Orientation):
                    Orientation orientation = Converters.Convert<Orientation>("Orientation", entry.Value);
                    ValidateOrientation(orientation);
                    if (_styleOrientation.Apply(orientation))
                        NotifyPropertyChanged(OrientationChangedArgs);
                    break;
                case nameof(IndicatorSize):
                    float indicatorSize = Converters.Convert<float>("Single", entry.Value);
                    ValidateIndicatorSize(indicatorSize);
                    if (_styleIndicatorSize.Apply(indicatorSize))
                        NotifyPropertyChanged(IndicatorSizeChangedArgs);
                    break;
                case nameof(IndicatorSpacing):
                    float indicatorSpacing = Converters.Convert<float>("Single", entry.Value);
                    ValidateSpacing(indicatorSpacing);
                    if (_styleIndicatorSpacing.Apply(indicatorSpacing))
                        NotifyPropertyChanged(IndicatorSpacingChangedArgs);
                    break;
                case nameof(IsInteractive):
                    bool isInteractive = Converters.Convert<bool>("Boolean", entry.Value);
                    if (_styleIsInteractive.Apply(isInteractive))
                        NotifyPropertyChanged(IsInteractiveChangedArgs);
                    break;
            }
        }
        if (countChanged)
            NotifyPropertyChanged(PageCountChangedArgs);
        if (countChanged || selectionChanged)
            NotifySelection();
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(PageCount) => _stylePageCount.HasLocalValue,
        nameof(SelectedIndex) => _styleSelectedIndex.HasLocalValue,
        nameof(Orientation) => _styleOrientation.HasLocalValue,
        nameof(IndicatorSize) => _styleIndicatorSize.HasLocalValue,
        nameof(IndicatorSpacing) => _styleIndicatorSpacing.HasLocalValue,
        nameof(IsInteractive) => _styleIsInteractive.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(PageCount):
                if (_stylePageCount.ClearLocal())
                {
                    NotifyPropertyChanged(PageCountChangedArgs);
                    NotifySelection();
                }
                break;
            case nameof(SelectedIndex):
                if (_styleSelectedIndex.ClearLocal())
                    NotifySelection();
                break;
            case nameof(Orientation):
                if (_styleOrientation.ClearLocal())
                    NotifyPropertyChanged(OrientationChangedArgs);
                break;
            case nameof(IndicatorSize):
                if (_styleIndicatorSize.ClearLocal())
                    NotifyPropertyChanged(IndicatorSizeChangedArgs);
                break;
            case nameof(IndicatorSpacing):
                if (_styleIndicatorSpacing.ClearLocal())
                    NotifyPropertyChanged(IndicatorSpacingChangedArgs);
                break;
            case nameof(IsInteractive):
                if (_styleIsInteractive.ClearLocal())
                    NotifyPropertyChanged(IsInteractiveChangedArgs);
                break;
            default:
                base.ResetStyleProperty(property);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _stylePageCount.BeginStyle(0);
        _styleSelectedIndex.BeginStyle(0);
        _styleOrientation.BeginStyle(Orientation.Horizontal);
        _styleIndicatorSize.BeginStyle(16f);
        _styleIndicatorSpacing.BeginStyle(6f);
        _styleIsInteractive.BeginStyle(true);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        bool countChanged = _stylePageCount.CommitStyle();
        bool selectionChanged = _styleSelectedIndex.CommitStyle();
        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleIndicatorSize.CommitStyle())
            NotifyPropertyChanged(IndicatorSizeChangedArgs);
        if (_styleIndicatorSpacing.CommitStyle())
            NotifyPropertyChanged(IndicatorSpacingChangedArgs);
        if (_styleIsInteractive.CommitStyle())
            NotifyPropertyChanged(IsInteractiveChangedArgs);
        if (countChanged)
            NotifyPropertyChanged(PageCountChangedArgs);
        if (countChanged || selectionChanged)
            NotifySelection();
    }
}

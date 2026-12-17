using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays a compact strip of items with single selection and equal-size default segments.</summary>
/// <remarks>Custom item templates receive selection state through IsItemSelected. Orientation and spacing configure the default items panel.</remarks>
public sealed partial class SegmentedControl : ItemsControl
{
    /// <summary>Identifies changes to the layout axis.</summary>
    private static readonly PropertyChangedEventArgs OrientationChangedArgs = new(nameof(Orientation));

    /// <summary>Identifies changes to the selected source index.</summary>
    private static readonly PropertyChangedEventArgs SelectedIndexChangedArgs = new(nameof(SelectedIndex));

    /// <summary>Identifies changes to the selected source item.</summary>
    private static readonly PropertyChangedEventArgs SelectedItemChangedArgs = new(nameof(SelectedItem));

    /// <summary>Identifies changes to segment spacing.</summary>
    private static readonly PropertyChangedEventArgs SpacingChangedArgs = new(nameof(Spacing));

    /// <summary>Tracks the presentation pressed by the active pointer.</summary>
    private Control? _pressed;

    /// <summary>Tracks the last selected presentation so local selection survives item moves.</summary>
    private Control? _selectedPresentation;

    /// <summary>Identifies the pointer owning the current press.</summary>
    private ControlPointer? _pressedPointer;

    /// <summary>Stores the preferred layout axis.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

    /// <summary>Stores the configured gap between segments.</summary>
    private StyleProperty<float> _styleSpacing = new(0f);

    /// <summary>Stores the requested selection index.</summary>
    private StyleProperty<int> _styleSelectedIndex = new(0);

    /// <summary>Stores the most recently reported effective index.</summary>
    private int _lastIndex = -1;

    /// <summary>Stores the most recently reported selected data item.</summary>
    private object? _lastItem;

    /// <summary>Occurs when the effective selected index or source item changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Initializes an empty strip with a horizontal equal-size panel and a default segment presenter.</summary>
    public SegmentedControl()
    {
        ItemsPanel = new DelegateTemplate<ItemsControl, ContainerControl>(static owner => new SegmentPanel((SegmentedControl)owner));
        ItemTemplate = new DelegateTemplate<object?, Control>(static item => item as Control ?? new SegmentItem(item));
        SelectionState = index => index == SelectedIndex;
        SelectionOwner = this;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(SegmentedControl);

    /// <inheritdoc/>
    protected override bool DrawsDecoration => true;

    /// <summary>Gets the selected source index or sets the requested index. An empty source reports minus one.</summary>
    /// <remarks>A populated strip always selects one item. The requested index is clamped to available items at synchronization.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The requested index is less than minus one.</exception>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get => ItemCount == 0 ? -1 : Math.Clamp(_styleSelectedIndex.Value, 0, ItemCount - 1);
        set
        {
            VerifyTreeMutation();
            if (value < -1)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleSelectedIndex.SetLocal(value))
                SynchronizeSelection();
        }
    }

    /// <summary>Gets the selected source item rather than its visual presentation, or null when empty.</summary>
    public object? SelectedItem => SelectedIndex < 0 ? null : ItemFromIndex(SelectedIndex);

    /// <summary>Gets or sets the axis of the default equal-size segment panel. Defaults to horizontal.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not (Orientation.Horizontal or Orientation.Vertical))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative gap between segments in the default panel. Defaults to zero.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Spacing
    {
        get => _styleSpacing.Value;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }

    /// <summary>Checks whether the given segment currently owns the strip's pointer press.</summary>
    /// <param name="segment">The realized segment presentation.</param>
    /// <returns>True while that presentation is being pressed.</returns>
    internal bool IsSegmentPressed(Control segment) => ReferenceEquals(_pressed, segment);

    /// <inheritdoc/>
    internal override void Prepare()
    {
        int requested = _styleSelectedIndex.Value;
        Control? previous = _selectedPresentation;
        base.Prepare();
        if (previous is not null && requested == _styleSelectedIndex.Value && requested == _lastIndex && _styleSelectedIndex.HasLocalValue)
        {
            int moved = IndexFromContainer(previous);
            if (moved >= 0 && moved != requested)
                _styleSelectedIndex.SetLocal(moved);
        }
        SynchronizeSelection();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName is nameof(SelectedIndex) or nameof(SelectedItem))
        {
            InvalidateVisual();
            return;
        }
        base.OnPropertyChanged(notification);
        if ((notification.PropertyName is nameof(Orientation) or nameof(Spacing)) && ItemsPanelRoot is SegmentPanel panel)
            panel.InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void OnPreviewInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type == ControlInputEventType.PointerDown && input.Button == MouseButton.Left && _pressedPointer is null)
        {
            int index = IndexFromContainer(args.Source);
            if (index >= 0 && TryContainerFromIndex(index) is Control segment && segment.IsAvailable())
            {
                context.Focus(this);
                _pressed = segment;
                _pressedPointer = input.Pointer;
                context.CapturePointer(this);
                segment.InvalidateVisual();
                args.Handled = true;
            }
        }
        else if (_pressedPointer == input.Pointer)
        {
            if (input.Type == ControlInputEventType.PointerUp && input.Button == MouseButton.Left)
            {
                Control? pressed = _pressed;
                ClearPress();
                context.ReleasePointer(this);
                if (pressed is not null && pressed.IsAvailable() && context.Workspace.PointerHits(pressed, args.OriginalInput.Position))
                {
                    int index = IndexFromContainer(pressed);
                    if (index >= 0)
                        SelectedIndex = index;
                }
                args.Handled = true;
            }
            else if (input.Type == ControlInputEventType.PointerCancel)
            {
                ClearPress();
                args.Handled = true;
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        if (args.Input.Type != ControlInputEventType.KeyDown || !IsFocused)
            return;

        int direction, start;
        switch (args.Input.Key)
        {
            case Keys.Left:
            case Keys.Up:
                direction = -1;
                start = SelectedIndex - 1;
                break;
            case Keys.Right:
            case Keys.Down:
                direction = 1;
                start = SelectedIndex + 1;
                break;
            case Keys.Home:
                direction = 1;
                start = 0;
                break;
            case Keys.End:
                direction = -1;
                start = ItemCount - 1;
                break;
            default:
                return;
        }

        for (int i = start; i >= 0 && i < ItemCount; i += direction)
        {
            Control? segment = TryContainerFromIndex(i);
            if (segment is not null && !segment.IsAvailable())
                continue;
            SelectedIndex = i;
            ScrollIntoView(i);
            break;
        }
        args.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled() => ClearPress();

    /// <summary>Clears the current pointer press and refreshes the affected segment.</summary>
    private void ClearPress()
    {
        Control? pressed = _pressed;
        _pressed = null;
        _pressedPointer = null;
        pressed?.InvalidateVisual();
    }

    /// <summary>Reconciles the selected presentation, source data and notifications.</summary>
    private void SynchronizeSelection()
    {
        int index = SelectedIndex;
        object? item = SelectedItem;
        bool indexChanged = index != _lastIndex;
        bool itemChanged = !ReferenceEquals(item, _lastItem);
        _lastIndex = index;
        _lastItem = item;
        _selectedPresentation = index < 0 ? null : TryContainerFromIndex(index);
        RefreshSelectionState();
        if (indexChanged)
            NotifyPropertyChanged(SelectedIndexChangedArgs);
        if (itemChanged)
            NotifyPropertyChanged(SelectedItemChangedArgs);
        if (indexChanged || itemChanged)
            SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(SelectedIndex):
                    int selected = Converters.Convert<int>("Int32", entry.Value);
                    if (selected < -1)
                        throw new ArgumentOutOfRangeException(nameof(style), "The selected index cannot be less than minus one.");
                    if (_styleSelectedIndex.Apply(selected))
                        SynchronizeSelection();
                    break;
                case nameof(Orientation):
                    if (_styleOrientation.Apply(Converters.Convert<Orientation>("Orientation", entry.Value)))
                        NotifyPropertyChanged(OrientationChangedArgs);
                    break;
                case nameof(Spacing):
                    if (_styleSpacing.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(SpacingChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(SelectedIndex) => _styleSelectedIndex.HasLocalValue,
        nameof(Orientation) => _styleOrientation.HasLocalValue,
        nameof(Spacing) => _styleSpacing.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(SelectedIndex):
                if (_styleSelectedIndex.ClearLocal())
                    SynchronizeSelection();
                break;
            case nameof(Orientation):
                if (_styleOrientation.ClearLocal())
                    NotifyPropertyChanged(OrientationChangedArgs);
                break;
            case nameof(Spacing):
                if (_styleSpacing.ClearLocal())
                    NotifyPropertyChanged(SpacingChangedArgs);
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
        _styleSelectedIndex.BeginStyle(0);
        _styleOrientation.BeginStyle(Orientation.Horizontal);
        _styleSpacing.BeginStyle(0f);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        _styleSelectedIndex.CommitStyle();
        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationChangedArgs);
        if (_styleSpacing.CommitStyle())
            NotifyPropertyChanged(SpacingChangedArgs);
    }
}

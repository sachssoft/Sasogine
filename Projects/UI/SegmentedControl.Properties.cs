using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

public sealed partial class SegmentedControl
{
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
}

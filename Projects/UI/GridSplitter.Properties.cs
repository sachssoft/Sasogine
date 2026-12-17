using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class GridSplitter
{
    /// <summary>Gets or sets the axis along which adjacent panes are resized.</summary>
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            if (value is not (Orientation.Horizontal or Orientation.Vertical))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_orientation == value)
                return;
            Stop(true);
            SetNotify(ref _orientation, value, OrientationChangedArgs);
        }
    }

    /// <summary>Gets whether a pointer gesture is currently resizing the grid.</summary>
    public bool IsDragging => _pointer.HasValue;

    /// <summary>Gets or sets the positive arrow-key increment in logical pixels. Shift multiplies it by ten.</summary>
    public float KeyboardIncrement
    {
        get => _keyboardIncrement;
        set
        {
            if (!float.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _keyboardIncrement, value, KeyboardIncrementChangedArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative interactive minimum for both panes, in addition to their grid limits.</summary>
    public float MinimumPaneSize
    {
        get => _minimumPaneSize;
        set
        {
            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _minimumPaneSize, value, MinimumPaneSizeChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(GridSplitter);
}

using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Layouts;

public sealed partial class AdaptiveTilePanel
{
    /// <summary>Gets the logical tile slot size from the most recent arrangement, or zero when empty.</summary>
    /// <remarks>Child margins and explicit child sizes can reduce the displayed content inside a slot.</remarks>
    public Size2 ActualTileSize => _actualTileSize;

    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>Gets or sets the minimum logical tile dimensions. Both components must be finite and positive. Defaults to 16 by 16.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The value is outside the documented range.</exception>
    [StyleProperty(Category = "Layout")]
    public Size2 MinTileSize
    {
        get => _minTileSize.Value;
        set
        {
            ValidateTileSize(value);
            if (_minTileSize.SetLocal(value))
                NotifyPropertyChanged(MinTileSizeArgs);
        }
    }

    /// <summary>Gets or sets the wrapping direction. Horizontal fills rows; Vertical fills columns. Defaults to Horizontal.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The value is outside the documented range.</exception>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _orientation.Value;
        set
        {
            ValidateOrientation(value);
            if (_orientation.SetLocal(value))
                NotifyPropertyChanged(OrientationArgs);
        }
    }

    /// <summary>Gets or sets the preferred logical tile dimensions and, when enabled, their aspect ratio. Defaults to 128 by 128.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The value is outside the documented range.</exception>
    [StyleProperty(Category = "Layout")]
    public Size2 PreferredTileSize
    {
        get => _preferredTileSize.Value;
        set
        {
            ValidateTileSize(value);
            if (_preferredTileSize.SetLocal(value))
                NotifyPropertyChanged(PreferredTileSizeArgs);
        }
    }

    /// <summary>Gets or sets whether resizing preserves the preferred aspect ratio. Defaults to true; both minimum dimensions still apply.</summary>
    [StyleProperty(Category = "Behavior")]
    public bool PreserveAspectRatio
    {
        get => _preserveAspectRatio.Value;
        set
        {
            if (_preserveAspectRatio.SetLocal(value))
                NotifyPropertyChanged(PreserveAspectRatioArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative finite logical gap between tiles. Defaults to 8; there is no outer gap.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The value is outside the documented range.</exception>
    [StyleProperty(Category = "Layout")]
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
}

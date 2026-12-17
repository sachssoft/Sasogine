using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

public sealed partial class RangeSlider
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(RangeSlider);

    /// <summary>Gets or sets the lower endpoint, snapped to the step and constrained not to exceed the upper endpoint.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is not finite.</exception>
    [StyleProperty(Category = "Behavior")]
    public float LowerValue
    {
        get
        {
            ValidateRange();
            return MathF.Min(NormalizeValue(_styleLowerValue.Value), UpperValue);
        }
        set
        {
            VerifyTreeMutation();
            ValidateFinite(value);
            ValidateRange();
            _styleLowerValue.SetLocal(MathF.Min(NormalizeValue(value), UpperValue));
            NotifyValues();
        }
    }

    /// <summary>Gets or sets the upper endpoint, snapped to the step and constrained not to fall below the lower endpoint.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The assigned value is not finite.</exception>
    [StyleProperty(Category = "Behavior")]
    public float UpperValue
    {
        get
        {
            ValidateRange();
            return NormalizeValue(_styleUpperValue.Value);
        }
        set
        {
            VerifyTreeMutation();
            ValidateFinite(value);
            ValidateRange();
            _styleUpperValue.SetLocal(MathF.Max(NormalizeValue(value), LowerValue));
            NotifyValues();
        }
    }

    /// <summary>Gets or sets the horizontal or vertical axis of the slider.</summary>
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

    /// <summary>Gets or sets the thumb width and height in logical UI units. Both default to 24.</summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Size2 ThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            VerifyTreeMutation();
            ValidateSize(value, false);
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeChangedArgs);
        }
    }

    /// <summary>Gets or sets the track thickness in logical UI units. Defaults to 8.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TrackThickness
    {
        get => _styleTrackThickness.Value;
        set
        {
            VerifyTreeMutation();
            ValidateFinite(value);
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleTrackThickness.SetLocal(value))
                NotifyPropertyChanged(TrackThicknessChangedArgs);
        }
    }

    /// <summary>Gets the lower thumb bounds in workspace layout coordinates.</summary>
    public Bounds2 LowerThumbBounds => GetThumbBounds(LowerValue);

    /// <summary>Gets the upper thumb bounds in workspace layout coordinates.</summary>
    public Bounds2 UpperThumbBounds => GetThumbBounds(UpperValue);

    /// <summary>Gets whether the slider uses a horizontal layout.</summary>
    private bool IsHorizontal => Orientation == Orientation.Horizontal;

    /// <summary>Gets the thumb extent along the slider axis.</summary>
    private float ThumbExtent => IsHorizontal ? ThumbSize.Width : ThumbSize.Height;
}

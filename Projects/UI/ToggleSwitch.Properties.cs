namespace Sachssoft.Engine.Controls;

public partial class ToggleSwitch
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "ToggleSwitch";

    /// <summary>Gets the track bounds in workspace coordinates.</summary>
    public Bounds2 TrackBounds => new(ContentBounds.X, ContentBounds.Y + (ContentBounds.Height - TrackSize.Height) / 2, TrackSize.Width, TrackSize.Height);

    /// <summary>Gets the thumb bounds in workspace coordinates; checked places the thumb on the right; a null checked state returns empty bounds.</summary>
    public Bounds2 ThumbBounds
    {
        get
        {
            if (IsChecked is null)
                return Bounds2.Zero;

            Bounds2 track = TrackBounds;
            float inset = (track.Height - ThumbSize) / 2;
            return new Bounds2(IsChecked == true ? track.Right - inset - ThumbSize : track.X + inset, track.Y + inset, ThumbSize, ThumbSize);
        }
    }

    /// <summary>Gets the checked or unchecked interaction state; a mixed value uses the unchecked track.</summary>
    private string SwitchState => IsChecked == true ? !IsAvailable() ? "Checked.Disabled" : IsHeld ? "Checked.Pressed" : IsPointerOver ? "Checked.Hover" : "Checked.Normal" : !IsAvailable() ? "Unchecked.Disabled" : IsHeld ? "Unchecked.Pressed" : IsPointerOver ? "Unchecked.Hover" : "Unchecked.Normal";

    /// <summary>Gets or sets the logical track size. Width must be at least its height; both dimensions must be positive.</summary>
    [StyleProperty(Category = "Appearance", Unit = "px")]
    public Size2 TrackSize
    {
        get => _styleTrackSize.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleTrackSize.SetLocal(value))
                NotifyPropertyChanged(TrackSizeArgs);
        }
    }

    /// <summary>Gets or sets the logical thumb diameter. It must be positive and fit inside the track.</summary>
    [StyleProperty(Category = "Appearance", Step = 1, Unit = "px")]
    public float ThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap between the track and optional content.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TextSpacing
    {
        get => _styleTextSpacing.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleTextSpacing.SetLocal(value))
                NotifyPropertyChanged(TextSpacingArgs);
        }
    }

    /// <summary>Gets or sets the enabled thumb tint. DisabledTextColor is used when the switch is unavailable.</summary>
    [StyleProperty(Category = "Appearance")]
    public Color ThumbColor
    {
        get => _styleThumbColor.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleThumbColor.SetLocal(value))
                NotifyPropertyChanged(ThumbColorArgs);
        }
    }
}

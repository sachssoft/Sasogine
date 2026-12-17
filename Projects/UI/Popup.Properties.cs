using Microsoft.Xna.Framework;
using PopupPlacement = Sachssoft.Engine.Placement;

namespace Sachssoft.Engine.Controls;

public partial class Popup
{
    /// <summary>Gets whether this popup is currently attached as an overlay. Pending requests are not yet open.</summary>
    public bool IsOpen => _isOpen;

    /// <summary>Gets or sets the preferred edge of the target. When needed the opposite edge is used to fit the viewport.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied edge is unsupported.</exception>
    [StyleProperty(Category = "Layout")]
    public PopupPlacement Placement
    {
        get => _stylePlacement.Value;
        set
        {
            VerifyTreeMutation();
            ValidatePlacement(value);
            if (_stylePlacement.SetLocal(value))
                NotifyPropertyChanged(PlacementArgs);
        }
    }

    /// <summary>Gets or sets the logical X and Y offset added to anchored placement before viewport clamping.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A component is nonfinite.</exception>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Vector2 Offset
    {
        get => _styleOffset.Value;
        set
        {
            VerifyTreeMutation();
            ValidateOffset(value);
            if (_styleOffset.SetLocal(value))
                NotifyPropertyChanged(OffsetArgs);
        }
    }

    /// <summary>Gets or sets whether pressing Escape dismisses the active popup. Defaults to true.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool CloseOnEscape
    {
        get => _styleCloseOnEscape.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleCloseOnEscape.SetLocal(value))
                NotifyPropertyChanged(CloseOnEscapeArgs);
        }
    }

    /// <summary>Gets or sets whether an outside pointer press dismisses the popup. Defaults to true.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool CloseOnOutsideClick
    {
        get => _styleCloseOnOutsideClick.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleCloseOnOutsideClick.SetLocal(value))
                NotifyPropertyChanged(CloseOnOutsideClickArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Popup);
}

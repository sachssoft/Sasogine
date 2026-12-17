using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System.ComponentModel;
using PopupPlacement = Sachssoft.Engine.Placement;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays retained content as a nonmodal workspace overlay, optionally anchored to another control.</summary>
public partial class Popup : ContentControl
{
    /// <summary>Identifies changes to escape-key dismissal.</summary>
    private static readonly PropertyChangedEventArgs CloseOnEscapeArgs = new(nameof(CloseOnEscape));

    /// <summary>Identifies changes to outside-click dismissal.</summary>
    private static readonly PropertyChangedEventArgs CloseOnOutsideClickArgs = new(nameof(CloseOnOutsideClick));

    /// <summary>Identifies changes to the committed open state.</summary>
    private static readonly PropertyChangedEventArgs IsOpenArgs = new(nameof(IsOpen));

    /// <summary>Identifies changes to the placement offset.</summary>
    private static readonly PropertyChangedEventArgs OffsetArgs = new(nameof(Offset));

    /// <summary>Identifies changes to the preferred placement edge.</summary>
    private static readonly PropertyChangedEventArgs PlacementArgs = new(nameof(Placement));

    /// <summary>Stores the committed overlay state.</summary>
    private bool _isOpen;

    /// <summary>Stores the preferred edge and its local and styled values.</summary>
    private StyleProperty<PopupPlacement> _stylePlacement = new(PopupPlacement.Bottom);

    /// <summary>Stores the logical offset and its local and styled values.</summary>
    private StyleProperty<Vector2> _styleOffset = new(Vector2.Zero);

    /// <summary>Stores whether Escape dismisses the overlay.</summary>
    private StyleProperty<bool> _styleCloseOnEscape = new(true);

    /// <summary>Stores whether an outside pointer press dismisses the overlay.</summary>
    private StyleProperty<bool> _styleCloseOnOutsideClick = new(true);

    /// <summary>Initializes an empty, detached popup.</summary>
    public Popup() : base() { }

    /// <summary>Occurs after the overlay has been attached to its workspace.</summary>
    public event EventHandler? Opened;

    /// <summary>Occurs after the overlay has been detached and its reservation released.</summary>
    public event EventHandler? Closed;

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

    /// <summary>Opens the popup alongside an available control in its workspace.</summary>
    /// <param name="target">The control whose visual bounds determine the placement.</param>
    /// <exception cref="ArgumentNullException">The target is null.</exception>
    /// <exception cref="InvalidOperationException">The target is detached or unavailable, or the popup already has an owner.</exception>
    public void Open(Control target)
    {
        ArgumentNullException.ThrowIfNull(target);
        Workspace root = target.Workspace ?? throw new InvalidOperationException("The popup target is not attached to a workspace.");
        root.ShowAnchoredPopup(this, target);
    }

    /// <summary>Opens the popup at explicit logical workspace coordinates.</summary>
    /// <param name="workspace">The workspace hosting the nonmodal overlay.</param>
    /// <param name="bounds">The requested position and optional dimensions. Zero dimensions use the measured size.</param>
    /// <exception cref="ArgumentNullException">The workspace is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The bounds are nonfinite or have negative dimensions.</exception>
    /// <exception cref="InvalidOperationException">The popup already has an owner.</exception>
    public void Open(Workspace workspace, Bounds2 bounds)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        if (!float.IsFinite(bounds.X) || !float.IsFinite(bounds.Y) || !float.IsFinite(bounds.Width) ||
            !float.IsFinite(bounds.Height) || bounds.Width < 0 || bounds.Height < 0)
            throw new ArgumentOutOfRangeException(nameof(bounds));

        workspace.ShowPopup(this, bounds);
    }

    /// <summary>Closes an open or pending popup. A detached popup is unaffected.</summary>
    public void Close() => RootOwner?.ClosePopup(this);

    /// <summary>Publishes the open state after the workspace commits the overlay.</summary>
    internal void NotifyOpened()
    {
        if (SetNotify(ref _isOpen, true, IsOpenArgs))
            Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Publishes the closed state after the workspace releases the overlay.</summary>
    internal void NotifyClosed()
    {
        if (SetNotify(ref _isOpen, false, IsOpenArgs))
            Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Chooses the preferred or opposite edge and clamps the measured popup to the viewport.</summary>
    /// <param name="target">The anchor bounds in visual workspace coordinates.</param>
    /// <param name="viewport">The workspace's logical viewport size.</param>
    /// <param name="desired">The measured size of the popup.</param>
    /// <param name="placement">The preferred placement edge.</param>
    /// <param name="offset">The logical placement offset.</param>
    /// <returns>The popup layout slot within the viewport.</returns>
    internal static Bounds2 GetAnchoredBounds(Bounds2 target, Size2 viewport, Size2 desired, PopupPlacement placement, Vector2 offset)
    {
        float width = MathF.Min(viewport.Width, desired.Width);
        float height = MathF.Min(viewport.Height, desired.Height);
        bool vertical = placement is PopupPlacement.Top or PopupPlacement.Bottom;
        bool forward = placement is PopupPlacement.Bottom or PopupPlacement.Right;
        float preceding = vertical ? target.Top + offset.Y : target.Left + offset.X;
        float following = vertical ? viewport.Height - target.Bottom - offset.Y : viewport.Width - target.Right - offset.X;
        float extent = vertical ? height : width;
        float preferred = forward ? following : preceding;
        float opposite = forward ? preceding : following;
        if (extent > preferred && opposite > preferred)
            forward = !forward;

        float x = vertical ? target.Left : forward ? target.Right : target.Left - width;
        float y = !vertical ? target.Top : forward ? target.Bottom : target.Top - height;
        return new Bounds2(Math.Clamp(x + offset.X, 0, MathF.Max(0, viewport.Width - width)),
            Math.Clamp(y + offset.Y, 0, MathF.Max(0, viewport.Height - height)), width, height);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(CloseOnEscape):
                    if (_styleCloseOnEscape.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(CloseOnEscapeArgs);
                    break;
                case nameof(CloseOnOutsideClick):
                    if (_styleCloseOnOutsideClick.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(CloseOnOutsideClickArgs);
                    break;
                case nameof(Placement):
                    PopupPlacement placement = Converters.Convert<PopupPlacement>("Placement", entry.Value);
                    ValidatePlacement(placement);
                    if (_stylePlacement.Apply(placement))
                        NotifyPropertyChanged(PlacementArgs);
                    break;
                case nameof(Offset):
                    Vector2 offset = Converters.Convert<Vector2>("Vector2", entry.Value);
                    ValidateOffset(offset);
                    if (_styleOffset.Apply(offset))
                        NotifyPropertyChanged(OffsetArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(CloseOnEscape) => _styleCloseOnEscape.HasLocalValue,
        nameof(CloseOnOutsideClick) => _styleCloseOnOutsideClick.HasLocalValue,
        nameof(Offset) => _styleOffset.HasLocalValue,
        nameof(Placement) => _stylePlacement.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(CloseOnEscape):
                if (_styleCloseOnEscape.ClearLocal())
                    NotifyPropertyChanged(CloseOnEscapeArgs);
                break;
            case nameof(CloseOnOutsideClick):
                if (_styleCloseOnOutsideClick.ClearLocal())
                    NotifyPropertyChanged(CloseOnOutsideClickArgs);
                break;
            case nameof(Placement):
                if (_stylePlacement.ClearLocal())
                    NotifyPropertyChanged(PlacementArgs);
                break;
            case nameof(Offset):
                if (_styleOffset.ClearLocal())
                    NotifyPropertyChanged(OffsetArgs);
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
        _styleCloseOnEscape.BeginStyle(true);
        _styleCloseOnOutsideClick.BeginStyle(true);
        _stylePlacement.BeginStyle(PopupPlacement.Bottom);
        _styleOffset.BeginStyle(Vector2.Zero);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleCloseOnEscape.CommitStyle())
            NotifyPropertyChanged(CloseOnEscapeArgs);
        if (_styleCloseOnOutsideClick.CommitStyle())
            NotifyPropertyChanged(CloseOnOutsideClickArgs);
        if (_stylePlacement.CommitStyle())
            NotifyPropertyChanged(PlacementArgs);
        if (_styleOffset.CommitStyle())
            NotifyPropertyChanged(OffsetArgs);
    }

    /// <summary>Rejects unsupported placement edges.</summary>
    /// <param name="placement">The edge to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException">The edge is unsupported.</exception>
    private static void ValidatePlacement(PopupPlacement placement)
    {
        if (placement is not (PopupPlacement.Left or PopupPlacement.Top or PopupPlacement.Right or PopupPlacement.Bottom))
            throw new ArgumentOutOfRangeException(nameof(placement));
    }

    /// <summary>Rejects nonfinite placement offsets.</summary>
    /// <param name="offset">The logical offset to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException">A component is nonfinite.</exception>
    private static void ValidateOffset(Vector2 offset)
    {
        if (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y))
            throw new ArgumentOutOfRangeException(nameof(offset));
    }
}

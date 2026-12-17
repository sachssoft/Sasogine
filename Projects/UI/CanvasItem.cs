using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Hosts arbitrary content with independent position, size, scale, rotation and pivot.</summary>
/// <remarks>Size participates in content layout; Scale transforms the laid-out content.
/// Rotation uses radians, and RotationPivot uses normalized item coordinates.</remarks>
public partial class CanvasItem : ItemContainer, IControlTransform, ITransformPosition2,
    ITransformSize2, ITransformScale2, ITransformRotation2, ITransformRotationPivot2
{
    /// <summary>Identifies changes to AllowMove.</summary>
    private static readonly PropertyChangedEventArgs AllowMoveArgs = new(nameof(AllowMove));

    /// <summary>Identifies changes to AllowPivot.</summary>
    private static readonly PropertyChangedEventArgs AllowPivotArgs = new(nameof(AllowPivot));

    /// <summary>Identifies changes to AllowResize.</summary>
    private static readonly PropertyChangedEventArgs AllowResizeArgs = new(nameof(AllowResize));

    /// <summary>Identifies changes to AllowRotate.</summary>
    private static readonly PropertyChangedEventArgs AllowRotateArgs = new(nameof(AllowRotate));

    /// <summary>Identifies changes to AllowScale.</summary>
    private static readonly PropertyChangedEventArgs AllowScaleArgs = new(nameof(AllowScale));

    /// <summary>Identifies changes to IsLocked.</summary>
    private static readonly PropertyChangedEventArgs IsLockedArgs = new(nameof(IsLocked));

    /// <summary>Identifies position changes.</summary>
    private static readonly PropertyChangedEventArgs PositionArgs = new(nameof(Position));

    /// <summary>Identifies rotation changes.</summary>
    private static readonly PropertyChangedEventArgs RotationArgs = new(nameof(Rotation));

    /// <summary>Identifies pivot changes.</summary>
    private static readonly PropertyChangedEventArgs RotationPivotArgs = new(nameof(RotationPivot));

    /// <summary>Identifies scale changes.</summary>
    private static readonly PropertyChangedEventArgs ScaleArgs = new(nameof(Scale));

    /// <summary>Identifies size changes.</summary>
    private static readonly PropertyChangedEventArgs SizeArgs = new(nameof(Size));

    /// <summary>Stores the layout position relative to the canvas content origin.</summary>
    private Point2 _position;

    /// <summary>Stores the normalized rotation pivot.</summary>
    private Point2 _rotationPivot = new(.5f, .5f);

    /// <summary>Stores positive visual scale factors.</summary>
    private Vector2 _scale = Vector2.One;

    /// <summary>Stores whether AllowMove is enabled.</summary>
    private bool _allowMove = true;

    /// <summary>Stores whether AllowPivot is enabled.</summary>
    private bool _allowPivot = true;

    /// <summary>Stores whether AllowResize is enabled.</summary>
    private bool _allowResize = true;

    /// <summary>Stores whether AllowRotate is enabled.</summary>
    private bool _allowRotate = true;

    /// <summary>Stores whether AllowScale is enabled.</summary>
    private bool _allowScale = true;

    /// <summary>Stores whether IsLocked is enabled.</summary>
    private bool _isLocked;

    /// <summary>Stores the item's rotation in radians.</summary>
    private float _rotation;

    /// <summary>Creates an empty editable content host.</summary>
    public CanvasItem() : this(null)
    {
    }

    /// <summary>Creates an editable presenter for a data item.</summary>
    /// <param name="item">The item supplied by an item template.</param>
    public CanvasItem(object? item) : base(item)
    {
        Width = 100;
        Height = 100;
    }

    /// <summary>Builds the visual transform for specified layout bounds.</summary>
    /// <param name="bounds">The actual or proposed layout bounds.</param>
    /// <returns>The absolute layout-space visual transformation.</returns>
    internal Matrix GetVisualTransform(Bounds2 bounds)
    {
        float x = bounds.X + bounds.Width * RotationPivot.X;
        float y = bounds.Y + bounds.Height * RotationPivot.Y;
        return Matrix.CreateTranslation(-x, -y, 0)
                * Matrix.CreateScale(Scale.X, Scale.Y, 1)
                * Matrix.CreateRotationZ(Rotation)
                * Matrix.CreateTranslation(x, y, 0);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        base.OnPropertyChanged(notification);
        if (notification.PropertyName is nameof(Width) or nameof(Height))
            NotifyPropertyChanged(SizeArgs);
        Parent?.InvalidateMeasure();
    }
}

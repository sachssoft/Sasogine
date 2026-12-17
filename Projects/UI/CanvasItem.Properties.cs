using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class CanvasItem
{
    /// <summary>Gets or sets the item's layout position within its canvas.</summary>
    public Point2 Position
    {
        get => _position;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (SetNotify(ref _position, value, PositionArgs))
                Parent?.InvalidateMeasure();
        }
    }

    /// <summary>Gets or sets the unscaled layout dimensions through Width and Height.</summary>
    public Size2 Size
    {
        get => new(Width ?? 100, Height ?? 100);
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value.Width) || !float.IsFinite(value.Height) || value.Width <= 0 || value.Height <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            Width = value.Width;
            Height = value.Height;
        }
    }

    /// <summary>Gets or sets positive visual scale factors without changing content layout size.</summary>
    public Vector2 Scale
    {
        get => _scale;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || value.X < .001f || value.Y < .001f)
                throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _scale, value, ScaleArgs);
        }
    }

    /// <summary>Gets or sets the visual rotation in radians.</summary>
    public float Rotation
    {
        get => _rotation;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _rotation, value, RotationArgs);
        }
    }

    /// <summary>Gets or sets the normalized pivot. Values outside the item are supported.</summary>
    public Point2 RotationPivot
    {
        get => _rotationPivot;
        set
        {
            VerifyTreeMutation();
            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
                throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _rotationPivot, value, RotationPivotArgs);
        }
    }

    /// <summary>Gets or sets whether editor gestures are disabled for this item.</summary>
    public bool IsLocked
    {
        get => _isLocked;
        set
        {
            VerifyTreeMutation();
            SetNotify(ref _isLocked, value, IsLockedArgs);
        }
    }

    /// <summary>Gets or sets whether the canvas can move this item.</summary>
    public bool AllowMove
    {
        get => _allowMove;
        set
        {
            VerifyTreeMutation();
            SetNotify(ref _allowMove, value, AllowMoveArgs);
        }
    }

    /// <summary>Gets or sets whether the canvas can change the item's layout size.</summary>
    public bool AllowResize
    {
        get => _allowResize;
        set
        {
            VerifyTreeMutation();
            SetNotify(ref _allowResize, value, AllowResizeArgs);
        }
    }

    /// <summary>Gets or sets whether the canvas can change the item's visual scale.</summary>
    public bool AllowScale
    {
        get => _allowScale;
        set
        {
            VerifyTreeMutation();
            SetNotify(ref _allowScale, value, AllowScaleArgs);
        }
    }

    /// <summary>Gets or sets whether rotation gestures are enabled.</summary>
    public bool AllowRotate
    {
        get => _allowRotate;
        set
        {
            VerifyTreeMutation();
            SetNotify(ref _allowRotate, value, AllowRotateArgs);
        }
    }

    /// <summary>Gets or sets whether the pivot handle can be moved.</summary>
    public bool AllowPivot
    {
        get => _allowPivot;
        set
        {
            VerifyTreeMutation();
            SetNotify(ref _allowPivot, value, AllowPivotArgs);
        }
    }

    /// <inheritdoc/>
    public Matrix VisualTransform => GetVisualTransform(Bounds);
}

using Microsoft.Xna.Framework;
using Sachssoft.Engine.Gameplay.Curves;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

public partial class VirtualJoystick
{
    /// <summary>
    /// Gets normalized output. Positive Y points down unless InvertY is enabled.
    /// </summary>
    public Vector2 Value => _value;

    /// <summary>
    /// Gets the physical normalized knob displacement before dead zone, curve or inversion.
    /// </summary>
    public Vector2 RawValue => _raw;

    /// <summary>
    /// Gets whether one pointer is currently held.
    /// </summary>
    public bool IsActive => _pointer.HasValue;

    /// <summary>
    /// Gets the held pointer identity.
    /// </summary>
    public ControlPointer? ActivePointer => _pointer;

    /// <summary>
    /// Gets the current center in root coordinates.
    /// </summary>
    public Vector2 Center => _center;

    /// <summary>
    /// Gets the actual travel radius after available layout space is considered.
    /// </summary>
    public float EffectiveRadius => _radius;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "VirtualJoystick";

    /// <summary>
    /// Gets or sets joystick MovementMode.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public JoystickMovementMode MovementMode
    {
        get
        {
            return ConfigMovementMode;
        }

        set => ConfigMovementMode = value;
    }

    /// <summary>
    /// Gets or sets joystick PlacementMode.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public JoystickPlacementMode PlacementMode
    {
        get
        {
            return ConfigPlacementMode;
        }

        set => ConfigPlacementMode = value;
    }

    /// <summary>
    /// Gets or sets joystick CustomAxis.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public Vector2 CustomAxis
    {
        get
        {
            return ConfigCustomAxis;
        }

        set => ConfigCustomAxis = value;
    }

    /// <summary>
    /// Gets or sets joystick Radius.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public float Radius
    {
        get
        {
            return ConfigRadius;
        }

        set => ConfigRadius = value;
    }

    /// <summary>
    /// Gets or sets joystick ThumbSize.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Size2 ThumbSize
    {
        get
        {
            return ConfigThumbSize;
        }

        set => ConfigThumbSize = value;
    }

    /// <summary>
    /// Gets or sets joystick DeadZone.
    /// </summary>
    [StyleProperty(Category = "Interaction", Min = 0, Max = 1, Step = 0.01)]
    public float DeadZone
    {
        get
        {
            return ConfigDeadZone;
        }

        set => ConfigDeadZone = value;
    }

    /// <summary>
    /// Gets or sets joystick ReturnToCenter.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool ReturnToCenter
    {
        get
        {
            return ConfigReturnToCenter;
        }

        set => ConfigReturnToCenter = value;
    }

    /// <summary>
    /// Gets or sets joystick InvertX.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool InvertX
    {
        get
        {
            return ConfigInvertX;
        }

        set => ConfigInvertX = value;
    }

    /// <summary>
    /// Gets or sets joystick InvertY.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool InvertY
    {
        get
        {
            return ConfigInvertY;
        }

        set => ConfigInvertY = value;
    }

    /// <summary>
    /// Gets or sets joystick ResponseCurve.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public Sachssoft.Engine.Gameplay.Curves.CurveBase? ResponseCurve
    {
        get
        {
            return ConfigResponseCurve;
        }

        set => ConfigResponseCurve = value;
    }

    private float ThumbDiameter => MathF.Min(ConfigThumbSize.Width, ConfigThumbSize.Height);

    private Vector2 Axis => ConfigMovementMode switch
    {
        JoystickMovementMode.Horizontal => Vector2.UnitX,
        JoystickMovementMode.Vertical => Vector2.UnitY,
        JoystickMovementMode.CustomAxis => Normalize(ConfigCustomAxis),
        _ => Vector2.Zero
    };

    internal Size2 ConfigThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeChangedArgs);
        }
    }

    internal JoystickMovementMode ConfigMovementMode
    {
        get => _styleMovementMode.Value;
        set
        {
            if (_styleMovementMode.SetLocal(value))
                NotifyPropertyChanged(MovementModeChangedArgs);
        }
    }

    internal JoystickPlacementMode ConfigPlacementMode
    {
        get => _stylePlacementMode.Value;
        set
        {
            if (_stylePlacementMode.SetLocal(value))
                NotifyPropertyChanged(PlacementModeChangedArgs);
        }
    }

    internal Vector2 ConfigCustomAxis
    {
        get => _styleCustomAxis.Value;
        set
        {
            if (_styleCustomAxis.SetLocal(value))
                NotifyPropertyChanged(CustomAxisChangedArgs);
        }
    }

    internal float ConfigRadius
    {
        get => _styleRadius.Value;
        set
        {
            if (_styleRadius.SetLocal(value))
                NotifyPropertyChanged(RadiusChangedArgs);
        }
    }

    internal float ConfigDeadZone
    {
        get => _styleDeadZone.Value;
        set
        {
            if (_styleDeadZone.SetLocal(value))
                NotifyPropertyChanged(DeadZoneChangedArgs);
        }
    }

    internal bool ConfigReturnToCenter
    {
        get => _styleReturnToCenter.Value;
        set
        {
            if (_styleReturnToCenter.SetLocal(value))
                NotifyPropertyChanged(ReturnToCenterChangedArgs);
        }
    }

    internal bool ConfigInvertX
    {
        get => _styleInvertX.Value;
        set
        {
            if (_styleInvertX.SetLocal(value))
                NotifyPropertyChanged(InvertXChangedArgs);
        }
    }

    internal bool ConfigInvertY
    {
        get => _styleInvertY.Value;
        set
        {
            if (_styleInvertY.SetLocal(value))
                NotifyPropertyChanged(InvertYChangedArgs);
        }
    }

    internal Sachssoft.Engine.Gameplay.Curves.CurveBase? ConfigResponseCurve
    {
        get => _styleResponseCurve.Value;
        set
        {
            if (_styleResponseCurve.SetLocal(value))
                NotifyPropertyChanged(ResponseCurveChangedArgs);
        }
    }
}

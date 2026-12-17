using Microsoft.Xna.Framework;
using System;

namespace Sachssoft.Engine.Controls;

public partial class Spinner
{
    /// <summary>
    /// Gets or sets whether the indicator advances.
    /// </summary>
    [StyleProperty(Category = "Animation")]
    public bool IsSpinning { get => ConfigIsSpinning; set => ConfigIsSpinning = value; }

    /// <summary>
    /// Gets normalized rotation phase.
    /// </summary>
    public float Phase => (float)_phase;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Spinner";

    internal bool ConfigIsSpinning
    {
        get => _styleIsSpinning.Value;
        set
        {
            if (_styleIsSpinning.SetLocal(value))
                NotifyPropertyChanged(IsSpinningChangedArgs);
        }
    }

    internal float ConfigAnimationSpeed
    {
        get => _styleAnimationSpeed.Value;
        set
        {
            if (_styleAnimationSpeed.SetLocal(value))
                NotifyPropertyChanged(AnimationSpeedChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets AnimationSpeed; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Animation")]
    public float AnimationSpeed { get => ConfigAnimationSpeed; set => ConfigAnimationSpeed = value; }
}

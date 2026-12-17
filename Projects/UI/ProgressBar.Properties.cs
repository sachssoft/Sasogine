using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class ProgressBar
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "ProgressBar";

    /// <summary>Gets or sets the insets between the track and the progress fill.</summary>
    [StyleProperty(Category = "Layout")]
    public Insets2 FillPadding
    {
        get => _styleFillPadding.Value;
        set
        {
            if (_styleFillPadding.SetLocal(value))
                NotifyPropertyChanged(FillPaddingArgs);
        }
    }

    /// <summary>Gets or sets whether the indicator displays a known completion fraction or an indeterminate animation.</summary>
    [StyleProperty(Category = "Behavior")]
    public ProgressBarMode Mode
    {
        get => _styleMode.Value;
        set
        {
            if (_styleMode.SetLocal(value))
                NotifyPropertyChanged(ModeArgs);
        }
    }

    /// <summary>Gets or sets whether determinate progress displays a centered percentage label.</summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowPercentage
    {
        get => _styleShowPercentage.Value;
        set
        {
            if (_styleShowPercentage.SetLocal(value))
                NotifyPropertyChanged(ShowPercentageArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative number of indeterminate animation cycles per second; defaults to 1.</summary>
    [StyleProperty(Category = "Behavior", Min = 0, Step = 0.1)]
    public float AnimationSpeed
    {
        get => _styleAnimationSpeed.Value;
        set
        {
            if (_styleAnimationSpeed.SetLocal(value))
                NotifyPropertyChanged(AnimationSpeedArgs);
        }
    }
}

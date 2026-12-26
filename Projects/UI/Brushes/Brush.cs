using System;
using System.ComponentModel;
using Sachssoft.Engine.Controls.Drawing;

namespace Sachssoft.Engine.Controls.Brushes;

/// <summary>
/// Defines the visual appearance of a rectangular control area.
/// </summary>
/// <remarks>Controls borrow brush instances and observe their changes while attached to a workspace.
/// Mutate a brush on the UI thread of its attached consumers.</remarks>
public abstract class Brush : Element
{
    /// <summary>Identifies changes to the brush opacity.</summary>
    private static readonly PropertyChangedEventArgs OpacityChangedArgs = new(nameof(Opacity));

    /// <summary>
    /// Stores the opacity independently of the drawing context.
    /// </summary>
    private float _opacity = 1f;

    /// <summary>
    /// Gets or sets the brush opacity independently of the control opacity.
    /// </summary>
    /// <value>A finite value between zero (transparent) and one (opaque).</value>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside the valid range or is not finite.</exception>
    public float Opacity
    {
        get => _opacity;
        set
        {
            if (!float.IsFinite(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value));

            SetNotify(ref _opacity, value, OpacityChangedArgs);
        }
    }

    /// <summary>
    /// Draws the brush within the specified destination bounds.
    /// </summary>
    /// <param name="context">The active control drawing context.</param>
    /// <param name="destination">The destination bounds in local coordinates.</param>
    /// <remarks>Implementations must apply the brush opacity independently of the opacity already applied by the context.</remarks>
    public abstract void Draw(ControlDrawContext context, Bounds2 destination);
}

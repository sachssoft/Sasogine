using System;
using Microsoft.Xna.Framework;

namespace Sachssoft.Engine.Controls.Brushes;

/// <summary>
/// Provides conversions between brushes and premultiplied colors.
/// </summary>
public static class BrushExtensions
{
    /// <summary>Creates a solid color brush from a premultiplied color.</summary>
    /// <param name="color">The premultiplied fill color.</param>
    /// <returns>A new solid color brush with full opacity.</returns>
    public static SolidColorBrush ToBrush(this Color color) => new(color);

    /// <summary>Converts a solid color brush to its effective premultiplied color.</summary>
    /// <param name="brush">The brush to convert.</param>
    /// <returns>The effective color including brush opacity.</returns>
    /// <exception cref="ArgumentNullException">The brush is null.</exception>
    /// <exception cref="NotSupportedException">The brush cannot be represented by a single color.</exception>
    public static Color ToColor(this Brush brush)
    {
        ArgumentNullException.ThrowIfNull(brush);

        if (brush.TryGetColor(out Color color))
            return color;

        throw new NotSupportedException("The brush cannot be represented by a single color.");
    }

    /// <summary>Attempts to obtain the effective premultiplied color of a brush.</summary>
    /// <param name="brush">The brush to convert, or null.</param>
    /// <param name="color">The effective color including brush opacity, or the default color on failure.</param>
    /// <returns>Whether the brush can be represented by a single color.</returns>
    public static bool TryGetColor(this Brush? brush, out Color color)
    {
        if (brush is SolidColorBrush solid)
        {
            color = solid.Color * solid.Opacity;
            return true;
        }

        color = default;
        return false;
    }

    /// <summary>Determines whether two brushes have equivalent visual properties.</summary>
    /// <param name="brush">The first brush.</param>
    /// <param name="other">The second brush.</param>
    /// <returns>Whether both brushes have equivalent visual properties.</returns>
    public static bool VisualEquals(this Brush? brush, Brush? other)
    {
        if (ReferenceEquals(brush, other))
            return true;

        if (brush is null || other is null || brush.Opacity != other.Opacity)
            return false;

        return (brush, other) switch
        {
            (SolidColorBrush left, SolidColorBrush right) => left.Color == right.Color,
            (TextureBrush left, TextureBrush right) =>
                ReferenceEquals(left.Region, right.Region) &&
                left.Tint == right.Tint && left.AlphaMode == right.AlphaMode,
            _ => false
        };
    }
}

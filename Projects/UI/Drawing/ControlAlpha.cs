using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics;

namespace Sachssoft.Engine.Controls.Drawing;

/// <summary>
/// Provides the alpha conversion and blend contract shared by both UI renderers.
/// </summary>
internal static class ControlAlpha
{
    /// <summary>
    /// Creates a caller-owned blend state that composites straight RGB into a premultiplied target.
    /// </summary>
    /// <returns>The blend state, which the caller must dispose.</returns>
    internal static BlendState CreateStraightBlend() => new()
    {
        ColorSourceBlend = Blend.SourceAlpha,
        ColorDestinationBlend = Blend.InverseSourceAlpha,
        AlphaSourceBlend = Blend.One,
        AlphaDestinationBlend = Blend.InverseSourceAlpha
    };

    /// <summary>
    /// Converts the premultiplied UI tint into straight RGB while preserving composed opacity.
    /// </summary>
    /// <param name="tint">The premultiplied tint before control opacity is applied.</param>
    /// <param name="alpha">The composed tint and control alpha.</param>
    /// <returns>The straight RGB tint with the supplied alpha.</returns>
    internal static Color StraightTint(Color tint, byte alpha)
    {
        if (tint.A == 0 || alpha == 0)
            return Color.Transparent;

        if (tint.A == 255)
            return new Color(tint.R, tint.G, tint.B, alpha);

        int a = tint.A;
        return new Color(Math.Min(255, (tint.R * 255 + a / 2) / a),
            Math.Min(255, (tint.G * 255 + a / 2) / a),
            Math.Min(255, (tint.B * 255 + a / 2) / a), (int)alpha);
    }

    /// <summary>
    /// Rejects unsupported texture alpha representations before drawing or assigning a property.
    /// </summary>
    /// <param name="mode">The texture alpha representation.</param>
    /// <exception cref="ArgumentOutOfRangeException">The mode is not defined.</exception>
    internal static void Validate(TextureAlphaMode mode)
    {
        if (mode is not (TextureAlphaMode.Premultiplied or TextureAlphaMode.Straight))
            throw new ArgumentOutOfRangeException(nameof(mode));
    }
}

using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics;
namespace Sachssoft.Engine.Controls.Drawing;
/// <summary>
/// Describes a contiguous index range, its eight caller-owned textures and their shared alpha representation.
/// </summary>
/// <param name="StartIndex">The first index of the run.</param>
/// <param name="IndexCount">The number of indices in the run.</param>
/// <param name="Texture0">The first caller-owned texture.</param>
/// <param name="Texture1">The optional second texture.</param>
/// <param name="Texture2">The optional third texture.</param>
/// <param name="Texture3">The optional fourth texture.</param>
/// <param name="Texture4">The optional fifth texture.</param>
/// <param name="Texture5">The optional sixth texture.</param>
/// <param name="Texture6">The optional seventh texture.</param>
/// <param name="Texture7">The optional eighth texture.</param>
/// <param name="AlphaMode">The source alpha representation shared by the run.</param>
/// <param name="SamplerOverride">The optional glyph-specific sampler shared by all textures in the run.</param>
internal readonly record struct ControlTextureRun(int StartIndex, int IndexCount,
    Texture2D? Texture0, Texture2D? Texture1, Texture2D? Texture2, Texture2D? Texture3,
    Texture2D? Texture4, Texture2D? Texture5, Texture2D? Texture6, Texture2D? Texture7, TextureAlphaMode AlphaMode, SamplerState? SamplerOverride = null)
{
    /// <summary>Returns the caller-owned texture assigned to a texture slot.</summary>
    /// <param name="slot">The texture slot index from zero to seven.</param>
    /// <returns>The assigned texture, or null for an unused slot.</returns>
    internal Texture2D? GetTexture(int slot) => slot switch
    {
        0 => Texture0, 1 => Texture1, 2 => Texture2, 3 => Texture3,
        4 => Texture4, 5 => Texture5, 6 => Texture6, _ => Texture7
    };
}

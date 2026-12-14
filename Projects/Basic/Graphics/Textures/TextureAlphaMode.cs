namespace Sachssoft.Engine.Graphics;

/// <summary>
/// Specifies the relationship between stored texture RGB values and alpha.
/// </summary>
public enum TextureAlphaMode
{
    /// <summary>
    /// RGB values are already multiplied by the texture alpha.
    /// </summary>
    Premultiplied,

    /// <summary>
    /// RGB values are stored independently of the texture alpha.
    /// </summary>
    Straight
}

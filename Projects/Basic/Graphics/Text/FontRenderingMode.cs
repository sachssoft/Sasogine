namespace Sachssoft.Engine.Graphics.Text;

/// <summary>Defines the rasterization and sampling quality of text independently of ordinary textures.</summary>
public enum FontRenderingMode
{
    /// <summary>Preserves the original rasterization and renderer-specific sampling behavior.</summary>
    Default,

    /// <summary>Uses the original glyph resolution with nearest-neighbor sampling.</summary>
    Pixel,

    /// <summary>Uses the original glyph resolution with linear sampling.</summary>
    Smooth,

    /// <summary>Uses twice the dynamic glyph rasterization resolution and linear sampling where supported.</summary>
    Precise
}

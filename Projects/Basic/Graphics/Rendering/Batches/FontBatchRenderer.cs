using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Text;

namespace Sachssoft.Engine.Graphics.Rendering.Batches;

/// <summary>Forwards rasterized glyphs to the multi-texture frame batch.</summary>
/// <param name="device">Graphics device used to generate glyph textures.</param>
/// <param name="batch">Batch receiving the glyph quads.</param>
internal sealed class FontBatchRenderer(GraphicsDevice device, MultiFrameBatch batch) : IFontGlyphSink
{
    /// <summary>Gets the graphics device used to generate glyph textures.</summary>
    public GraphicsDevice GraphicsDevice => device;

    /// <summary>Gets or sets the sorting depth shared by the current text submission.</summary>
    internal float LayerDepth
    {
        get;
        set;
    }

    /// <summary>Submits a glyph quad with the current text sorting depth.</summary>
    /// <param name="texture">Texture containing the glyph.</param>
    /// <param name="topLeft">Top-left glyph vertex.</param>
    /// <param name="topRight">Top-right glyph vertex.</param>
    /// <param name="bottomLeft">Bottom-left glyph vertex.</param>
    /// <param name="bottomRight">Bottom-right glyph vertex.</param>
    public void DrawQuad(Texture2D texture, ref VertexPositionColorTexture topLeft, ref VertexPositionColorTexture topRight,
        ref VertexPositionColorTexture bottomLeft, ref VertexPositionColorTexture bottomRight) =>
        batch.AddGlyphQuad(texture, topLeft, topRight, bottomLeft, bottomRight, LayerDepth);
}

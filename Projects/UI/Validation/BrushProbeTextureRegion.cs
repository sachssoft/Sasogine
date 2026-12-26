using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Graphics.Textures;
using System;

/// <summary>Provides a texture region for brush observation tests without a graphics device.</summary>
internal sealed class BrushProbeTextureRegion : ITextureRegion
{
    /// <inheritdoc/>
    public void Draw(IFrameBatch batch, Bounds2 destination, Color color, float layerDepth = 0f)
    {
        throw new InvalidOperationException("Brush observation tests must not render a texture.");
    }
}

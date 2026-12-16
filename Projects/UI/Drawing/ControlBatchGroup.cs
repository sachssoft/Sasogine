using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics;

namespace Sachssoft.Engine.Controls.Drawing;

/// <summary>
/// Links draw items sharing a texture and alpha representation, with conservative bounds for safe regrouping.
/// </summary>
internal struct ControlBatchGroup
{
    /// <summary>The conservative union of all item bounds.</summary>
    internal Bounds2 Bounds;

    /// <summary>The first linked item index.</summary>
    internal int First;

    /// <summary>The number of ordered indices.</summary>
    internal int IndexCount;

    /// <summary>The last linked item index.</summary>
    internal int Last;

    /// <summary>The first index in the reordered index buffer.</summary>
    internal int StartIndex;

    /// <summary>The caller-owned source texture.</summary>
    internal Texture2D? Texture;

    /// <summary>The source alpha representation shared by the linked items.</summary>
    internal TextureAlphaMode AlphaMode;

    /// <summary>The optional glyph-specific sampler shared by the linked items.</summary>
    internal SamplerState? SamplerOverride;
}

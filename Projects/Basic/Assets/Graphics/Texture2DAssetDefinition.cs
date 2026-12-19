using Microsoft.Xna.Framework;
using Sachssoft.Engine.Components.Definitions;
using Sachssoft.Engine.Graphics;

namespace Sachssoft.Engine.Assets.Graphics
{
    /// <summary>
    /// Defines the configuration used to create a <see cref="Texture2DAsset"/>.
    /// </summary>
    public class Texture2DAssetDefinition : AssetDefinitionBase
    {
        /// <summary>
        /// Gets or sets the texture pattern.
        /// </summary>
        [DefinitionMember(Title = "Pattern", Category = Categories.Appearance)]
        public Texture2DPattern Pattern { get; set; } =
            Texture2DPattern.Stretch;

        /// <summary>
        /// Gets or sets the texture pattern mode.
        /// </summary>
        [DefinitionMember(Title = "Repeat", Category = Categories.Appearance)]
        public Texture2DPatternMode PatternMode { get; set; } =
            Texture2DPatternMode.Repeat;

        /// <summary>
        /// Gets or sets the diffuse color applied to the texture.
        /// </summary>
        [DefinitionMember(Title = "Diffuse Color", Category = Categories.Appearance)]
        public Color DiffuseColor { get; set; } =
            Color.White;

        /// <summary>
        /// Gets or sets the texture opacity.
        /// </summary>
        [DefinitionMember(Title = "Opacity", Category = Categories.Appearance)]
        public float Opacity { get; set; } = 1.0f;

        /// <summary>
        /// Gets or sets the texture filtering mode.
        /// </summary>
        [DefinitionMember(Title = "Filter Mode", Category = Categories.Rendering)]
        public Texture2DFilterMode FilterMode { get; set; } =
            Texture2DFilterMode.Point;

        /// <summary>
        /// Gets or sets the texture addressing mode.
        /// </summary>
        [DefinitionMember(Title = "Address Mode", Category = Categories.Rendering)]
        public Texture2DAddressMode AddressMode { get; set; } =
            Texture2DAddressMode.Clamp;

        /// <summary>
        /// Gets or sets the texture flip mode.
        /// </summary>
        [DefinitionMember(Title = "Flip Mode", Category = Categories.Rendering)]
        public Texture2DFlipMode FlipMode { get; set; } =
            Texture2DFlipMode.None;

        /// <summary>
        /// Gets or sets the texture blending mode.
        /// </summary>
        [DefinitionMember(Title = "Blend Mode", Category = Categories.Rendering)]
        public Texture2DBlendMode BlendMode { get; set; } =
            Texture2DBlendMode.AlphaBlend;

        /// <summary>
        /// Gets or sets a value indicating whether mipmaps are generated
        /// for the texture.
        /// </summary>
        [DefinitionMember(Title = "Use Mipmaps", Category = Categories.Rendering)]
        public bool UseMipmaps { get; set; } = false;
    }
}
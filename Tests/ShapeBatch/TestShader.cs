using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;

namespace Sachssoft.Sasogine.ShapeBatchTests;

/// <summary>Uses the built-in effect to validate batch uploads, texture binding and failure recovery.</summary>
internal sealed class TestShader : IShader
{
    /// <summary>Owns the GPU effect used by all fixture submissions.</summary>
    private readonly BasicEffect _effect;

    /// <summary>Creates a textured, vertex-tinted effect for the fixed 512-pixel target.</summary>
    /// <param name="device">The graphics device that owns the effect.</param>
    internal TestShader(GraphicsDevice device)
    {
        GraphicsDevice = device;
        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            TextureEnabled = true,
            World = Matrix.Identity,
            View = Matrix.Identity,
            Projection = Matrix.CreateOrthographicOffCenter(0, 512, 512, 0, 0, 1)
        };
    }

    /// <inheritdoc/>
    public GraphicsDevice GraphicsDevice
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public EffectTechnique CurrentTechnique
    {
        get => _effect.CurrentTechnique;
        set => _effect.CurrentTechnique = value;
    }

    /// <inheritdoc/>
    public Texture2D? Texture
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public Color Color
    {
        get;
        set;
    } = Color.White;

    /// <inheritdoc/>
    public float Opacity
    {
        get;
        set;
    } = 1;

    /// <inheritdoc/>
    public Effect Effect => _effect;

    /// <summary>Gets or sets whether to inject a deterministic GPU submission failure.</summary>
    internal bool FailOnApply
    {
        get;
        set;
    }

    /// <inheritdoc/>
    public void Apply()
    {
        if (FailOnApply)
            throw new ApplicationException("Injected shader failure.");

        _effect.DiffuseColor = Color.ToVector3();
        _effect.Alpha = Opacity * Color.A / 255f;
        _effect.Texture = Texture;
    }

    /// <inheritdoc/>
    public object Clone() => new TestShader(GraphicsDevice) { Color = Color, Opacity = Opacity };

    /// <inheritdoc/>
    public void Dispose() => _effect.Dispose();
}

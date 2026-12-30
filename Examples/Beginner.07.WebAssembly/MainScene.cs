using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Components.Rendering;
using Sachssoft.Engine.Graphics.Cameras;
using Sachssoft.Engine.Scenes;

namespace Sachssoft.Engine.Examples.WebAssembly;

/// <summary>Displays a simple clear color. Add gameplay components here.</summary>
public sealed class MainScene : BasicSceneBase
{
    /// <inheritdoc />
    public override ICamera CreateCamera(GraphicsDevice graphicsDevice, int index) => new Camera2();

    /// <inheritdoc />
    public override void Draw(SceneDrawContext context)
    {
        context.GraphicsDevice.Clear(Color.CornflowerBlue);
    }
}

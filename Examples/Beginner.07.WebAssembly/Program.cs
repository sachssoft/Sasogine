using Microsoft.Xna.Framework.Graphics;
using MonoGame.Runtime.Browser.WebGL2;
using Sachssoft.Engine;
using System.Runtime.Versioning;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Examples.WebAssembly;

/// <summary>Starts the application using the MonoGame browser lifecycle.</summary>
[SupportedOSPlatform("browser")]
internal static class Program
{
    /// <summary>Runs the game until the browser host requests exit.</summary>
    /// <returns>A task that completes when MonoGame stops and disposes the game.</returns>
    private static Task Main()
    {
        var configuration = new GameConfiguration
        {
            Graphics = new GraphicsConfiguration
            {
                Width = 800,
                Height = 480,
                Profile = GraphicsProfile.Reach
            }
        };
        return BrowserGame.RunAsync(new WebAssemblyApp(configuration));
    }
}

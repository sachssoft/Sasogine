using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Assets.Graphics;
using Sachssoft.Engine.Resources.Sources;

namespace Sachssoft.Engine.Examples.Assets;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var app = new AssetExample(args.Contains("--self-test"), !args.Contains("--no-reload"));
        app.Run();
    }
}

internal sealed class AssetExample(bool selfTest, bool reload) : GameApplicationBase
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"sasogine-reload-{Guid.NewGuid():N}.png");
    private Texture2DAsset _asset = null!;
    private SpriteBatch _batch = null!;
    private Texture2D _left = null!, _right = null!;
    private int _changes;
    private int _phase;
    private TimeSpan _phaseStart;
    private Texture2D? _previous;

    /// <inheritdoc/>
    protected override void ConfigureApplication(ApplicationConfiguration configuration)
    {
        base.ConfigureApplication(configuration);
        configuration.EnableDevelopmentAssetReload = reload;
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        base.LoadContent();
        WriteTexture(Color.CornflowerBlue);
        _asset = new Texture2DAsset("preview", new LocalFileSource(_path));
        IntegratedAssets.AddAndLoad(_asset);
        _left = _right = _asset.Instance;
        _asset.InstanceChanged += OnChanged;
        _batch = new SpriteBatch(GraphicsDevice);
        Window.Title = $"Asset reload | {_path}";
        Console.WriteLine(_path);
        if (selfTest)
        {
            Texture2D previous = _left;
            File.WriteAllText(_path, "invalid image");
            Require(!_asset.TryReload() && ReferenceEquals(previous, _asset.Instance) && !previous.IsDisposed, "Failed reload must retain texture");
            WriteTexture(Color.Orange);
            Require(_asset.TryReload() && _changes == 1 && ReferenceEquals(_left, _right) &&
                ReferenceEquals(_left, _asset.Instance) && previous.IsDisposed, "Shared replacement and disposal");
            Console.WriteLine("PASS: failed reload, shared replacement, recovery and disposal.");
            _previous = _asset.Instance;
        }
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (!selfTest) return;

        TimeSpan now = gameTime.TotalGameTime;
        if (_phase == 0)
        {
            _phaseStart = now;
            _phase = 1;
        }
        else if (_phase == 1 && now - _phaseStart >= TimeSpan.FromMilliseconds(400))
        {
            WriteTexture(Color.Green);
            File.SetLastWriteTimeUtc(_path, DateTime.UtcNow.AddSeconds(2));
            _phaseStart = now;
            _phase = 2;
        }
        else if (_phase == 2)
        {
            if (reload && _changes == 2)
            {
                Require(ReferenceEquals(_left, _right) && ReferenceEquals(_left, _asset.Instance) &&
                    _previous!.IsDisposed, "Automatic shared replacement and disposal");
                Console.WriteLine("PASS: automatic polling and shared replacement.");
                Exit();
            }
            else if (now - _phaseStart >= TimeSpan.FromSeconds(3))
            {
                Require(!reload && _changes == 1 && ReferenceEquals(_previous, _asset.Instance),
                    "Automatic reload timed out or disabled reload changed the instance");
                Console.WriteLine("PASS: disabled automatic reload.");
                Exit();
            }
        }
    }

    private void OnChanged(object? sender, EventArgs args)
    {
        _left = _right = _asset.Instance;
        Window.Title = $"Asset reload | Changes: {++_changes} | {_path}";
    }

    private void WriteTexture(Color color)
    {
        using var texture = new Texture2D(GraphicsDevice, 1, 1);
        texture.SetData(new[] { color });
        using var stream = File.Create(_path);
        texture.SaveAsPng(stream, 1, 1);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        _batch.Draw(_left, new Rectangle(40, 40, 160, 160), Color.White);
        _batch.Draw(_right, new Rectangle(240, 40, 160, 160), Color.White);
        _batch.End();
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        if (_asset is not null) _asset.InstanceChanged -= OnChanged;
        _batch?.Dispose();
        File.Delete(_path);
        base.UnloadContent();
    }
}

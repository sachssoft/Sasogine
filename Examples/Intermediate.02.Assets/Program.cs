using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Assets.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Resources.Sources;

namespace Sachssoft.Engine.Examples.Assets;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var app = new AssetExample(args.Contains("--self-test"), !args.Contains("--no-reload"), args.FirstOrDefault(arg => arg.EndsWith(".mgfxo", StringComparison.OrdinalIgnoreCase)));
        app.Run();
    }
}

internal sealed class AssetExample(bool selfTest, bool reload, string? shaderPath) : GameApplicationBase
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"sasogine-reload-{Guid.NewGuid():N}.png");
    private Texture2DAsset _asset = null!;
    private SpriteBatch _batch = null!;
    private Texture2D _left = null!, _right = null!;
    private int _changes;
    private int _phase;
    private TimeSpan _phaseStart;
    private Texture2D? _previous;
    private ShaderAsset? _shader;
    private Effect? _previousEffect;
    private int _shaderChanges;
    private int _errors;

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
        _asset.Error += (_, _) => _errors++;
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
            _errors = 0;
            if (shaderPath is not null) VerifyShader(shaderPath);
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
            if (_shader is not null)
            {
                string path = Path.ChangeExtension(_path, ".mgfxo");
                File.WriteAllBytes(path, File.ReadAllBytes(shaderPath!));
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(2));
            }
            _phaseStart = now;
            _phase = 2;
        }
        else if (_phase == 2)
        {
            if (reload && _changes == 2 && (_shader is null || _shaderChanges == 2))
            {
                Require(ReferenceEquals(_left, _right) && ReferenceEquals(_left, _asset.Instance) &&
                    _previous!.IsDisposed, "Automatic shared replacement and disposal");
                Console.WriteLine("PASS: automatic polling and shared replacement.");
                if (_shader is not null)
                {
                    Require(_previousEffect!.IsDisposed && !_shader.Instance.Effect.IsDisposed, "Automatic shader disposal");
                    Console.WriteLine("PASS: automatic shader polling and disposal.");
                }
                _previous = _asset.Instance;
                File.WriteAllText(_path, "invalid image");
                File.SetLastWriteTimeUtc(_path, DateTime.UtcNow.AddSeconds(4));
                _phaseStart = now;
                _phase = 3;
            }
            else if (now - _phaseStart >= TimeSpan.FromSeconds(3))
            {
                Require(!reload && _changes == 1 && ReferenceEquals(_previous, _asset.Instance) &&
                    (_shader is null || (_shaderChanges == 1 && ReferenceEquals(_previousEffect, _shader.Instance.Effect))),
                    "Automatic reload timed out or disabled reload changed the instance");
                Console.WriteLine("PASS: disabled automatic reload.");
                Exit();
            }
        }
        else if (_phase == 3)
        {
            Require(_changes == 2 && ReferenceEquals(_previous, _asset.Instance) && !_previous!.IsDisposed,
                "Invalid automatic reload must preserve the instance");
            if (now - _phaseStart < TimeSpan.FromMilliseconds(200))
                Require(_errors == 0, "Reload must wait for debounce");
            if (now - _phaseStart >= TimeSpan.FromSeconds(2))
            {
                Require(_errors == 3, "Invalid file must receive exactly three attempts");
                WriteTexture(Color.Purple);
                File.SetLastWriteTimeUtc(_path, DateTime.UtcNow.AddSeconds(6));
                _phaseStart = now;
                _phase = 4;
            }
        }
        else if (_phase == 4)
        {
            if (_changes == 3)
            {
                Require(_previous!.IsDisposed && ReferenceEquals(_left, _right), "Recovery after automatic retries");
                Console.WriteLine("PASS: debounce, bounded retries and automatic recovery.");
                Exit();
            }
            else Require(now - _phaseStart < TimeSpan.FromSeconds(3), "Automatic recovery timed out");
        }
    }

    private void VerifyShader(string source)
    {
        string path = Path.ChangeExtension(_path, ".mgfxo");
        byte[] bytes = File.ReadAllBytes(source);
        File.WriteAllBytes(path, bytes);
        {
            var asset = new ShaderAsset("reload-shader", new LocalFileSource(path), context => new ProbeShader(context.RawEffect));
            IntegratedAssets.AddAndLoad(asset);
            IShader previous = asset.Instance;
            Effect effect = previous.Effect;
            int changes = 0;
            asset.InstanceChanged += (_, _) => changes++;
            File.WriteAllBytes(path, new byte[] { 0, 1, 2 });
            Require(!asset.TryReload() && ReferenceEquals(previous, asset.Instance) && !effect.IsDisposed, "Failed shader reload");
            File.WriteAllBytes(path, bytes);
            Require(asset.TryReload() && changes == 1 && !ReferenceEquals(previous, asset.Instance) &&
                effect.IsDisposed && !asset.Instance.Effect.IsDisposed, "Shader recovery and disposal");
            _shader = asset;
            _previousEffect = asset.Instance.Effect;
            _shaderChanges = changes;
            asset.InstanceChanged += (_, _) => _shaderChanges++;
            Console.WriteLine("PASS: shader failure, recovery and effect disposal.");
        }
    }

    private sealed class ProbeShader(Effect effect) : ShaderBase(effect)
    {
        /// <inheritdoc/>
        public override ShaderBase Clone() => new ProbeShader(Effect.Clone()) { GraphicsDevice = GraphicsDevice };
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
        File.Delete(Path.ChangeExtension(_path, ".mgfxo"));
        base.UnloadContent();
    }
}

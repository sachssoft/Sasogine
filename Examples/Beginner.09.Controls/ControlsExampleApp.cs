using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Sachssoft.Engine.Graphics.Text;

namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Hosts the interactive Controls gallery and its optional screenshot capture.</summary>
internal sealed class ControlsExampleApp : GameApplicationBase
{
    /// <summary>Samples device input and queues text input for the workspace.</summary>
    private readonly ControlInputSampler _input = new();

    /// <summary>Contains the selected gallery page, skin, font, and optional snapshot path.</summary>
    private readonly ExampleOptions _options;

    /// <summary>Indicates whether the current frame has a valid viewport.</summary>
    private bool _frameReady;

    /// <summary>Owns the drawing resources for the gallery.</summary>
    private ControlDrawContext? _draw;

    /// <summary>Provides layout metrics using the same font as the drawing context.</summary>
    private ControlLayoutContext? _layout;

    /// <summary>Provides the gallery's controls and application-specific behavior.</summary>
    private ControlsExampleView? _view;

    /// <summary>Stores the optional screenshot render target.</summary>
    private RenderTarget2D? _snapshot;

    /// <summary>Owns the root control tree, input, and active skin.</summary>
    private Workspace? _workspace;

    /// <summary>Initializes the gallery with its graphics settings and command-line options.</summary>
    /// <param name="options">The options selected for the gallery.</param>
    internal ControlsExampleApp(ExampleOptions options) : base(new GameConfiguration
    {
        Graphics = new GraphicsConfiguration
        {
            Width = 1160,
            Height = 760,
            FullScreen = false,
            Profile = GraphicsProfile.Reach,
            DepthStencilFormat = DepthFormat.None,
            SynchronizeWithVerticalRetrace = true
        }
    })
    {
        _options = options;
        // Variable updates keep the telemetry interval tied to the actual game loop.
        IsFixedTimeStep = false;
    }

    /// <inheritdoc/>
    protected override void ConfigureApplication(ApplicationConfiguration configuration)
    {
        base.ConfigureApplication(configuration);
        configuration.StartScene = static _ => new ControlsExampleScene();
    }

    /// <inheritdoc/>
    protected override void Initialize()
    {
        Window.Title = "Sasogine Controls | DesktopGL";
        Window.AllowUserResizing = true;
        _view = new ControlsExampleView(ChangeSkin);
        _workspace = _view.Workspace;
        base.Initialize();
        Window.TextInput += OnTextInput;
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        base.LoadContent();
        Workspace workspace = _workspace!;
        var face = new FontFace(File.ReadAllBytes(_options.FontPath), Path.GetFileNameWithoutExtension(_options.FontPath));
        ExampleFontFamily.Register(workspace.Fonts, _options.FontPath, face);
        workspace.Content.FontName = ExampleFontFamily.Name;
        workspace.Content.FontSize = 20;
        IFont font = face.GetFont(20);
        _layout = new ControlLayoutContext(font);
        _draw = new ControlDrawContext(this, font, GraphicsDevice.Viewport.Bounds);
        ChangeSkin(_options.SkinId);
        workspace.InitializeGraphics(GraphicsDevice);
        UpdateSkinPalette();
        workspace.Registry.Clipboard = new ExampleClipboardService();
        ((TabControl)workspace.Content).SelectedIndex = _options.PageIndex;

        if (_options.SnapshotPath is not null)
            _snapshot = new RenderTarget2D(GraphicsDevice, 1160, 760);
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        Rectangle viewport = GraphicsDevice.Viewport.Bounds;
        _frameReady = viewport.Width > 0 && viewport.Height > 0;

        if (!_frameReady || _draw is null || _layout is null || _view is null || _workspace is null)
            return;

        // Sample devices once; Workspace owns the DPI transform and physical viewport size.
        bool snapshot = _options.SnapshotPath is not null;
        MouseState mouse = snapshot ? default : Mouse.GetState();
        KeyboardState keyboard = snapshot ? default : Keyboard.GetState();
        TouchCollection touches = snapshot ? default : TouchPanel.GetState();
        _workspace.Update(_input, mouse, keyboard, touches, viewport, gameTime.ElapsedGameTime, _layout, snapshot || IsActive);
        _view.Update();
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        if (!_frameReady || _draw is null || _view is null || _workspace is null)
            return;

        if (_snapshot is not null)
            GraphicsDevice.SetRenderTarget(_snapshot);

        base.Draw(gameTime);
        _draw.SetFrameTime(gameTime);
        _workspace.Draw(_draw);

        if (_snapshot is null || _options.SnapshotPath is not string path)
            return;

        GraphicsDevice.SetRenderTarget(null);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using (var stream = File.Create(path))
            _snapshot.SaveAsPng(stream, _snapshot.Width, _snapshot.Height);

        Console.WriteLine($"PASS: Controls example rendered. Snapshot: {path}");
        Exit();
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        Window.TextInput -= OnTextInput;
        _workspace?.Dispose();
        _draw?.Dispose();
        _snapshot?.Dispose();
        base.UnloadContent();
    }

    /// <summary>Selects a built-in skin and refreshes the gallery's palette.</summary>
    /// <param name="id">The identifier of the requested skin.</param>
    /// <exception cref="ArgumentException">The skin identifier is not recognized.</exception>
    private void ChangeSkin(string id)
    {
        SkinPreset preset = id switch
        {
            "dark" => SkinPreset.SachssoftDark,
            "light" => SkinPreset.SachssoftLight,
            "modern" => SkinPreset.SachssoftModern,
            "futuristic" => SkinPreset.SachssoftFuturistic,
            "medieval" => SkinPreset.SachssoftMedieval,
            _ => throw new ArgumentException("Unknown skin ID.", nameof(id))
        };
        _workspace!.SetSkin(preset);
        UpdateSkinPalette();
    }

    /// <summary>Applies the active skin's palette and updates the window title.</summary>
    private void UpdateSkinPalette()
    {
        if (_workspace!.Registry.Skin is { } skin)
        {
            _view!.ApplyPalette(skin);
            Window.Title = "Sasogine Controls | " + skin.Name;
        }
    }

    /// <summary>Queues typed characters when the interactive gallery is active.</summary>
    /// <param name="sender">The window raising the event.</param>
    /// <param name="args">The text input event arguments.</param>
    private void OnTextInput(object? sender, TextInputEventArgs args)
    {
        if (IsActive && _options.SnapshotPath is null)
            _input.AddText(args.Character);
    }
}

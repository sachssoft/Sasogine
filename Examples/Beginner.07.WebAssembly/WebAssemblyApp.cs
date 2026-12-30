using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Sachssoft.Engine;
using Sachssoft.Engine.Components.Rendering;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Layouts;
using Sachssoft.Engine.Controls.Styling;
using Sachssoft.Engine.Graphics.Paints;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Rendering.Batches;
using Sachssoft.Engine.Graphics.Text;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Examples.WebAssembly;

/// <summary>Exercises the native Sasogine rendering and control paths in a browser.</summary>
public sealed class WebAssemblyApp : GameApplicationBase
{
    /// <summary>Provides the pixel-coordinate camera for the triangle.</summary>
    private readonly Camera2 _camera = new();

    /// <summary>Samples keyboard, mouse and touch input for the controls.</summary>
    private readonly ControlInputSampler _input = new();

    /// <summary>Contains the triangle's reusable local-space contour.</summary>
    private readonly IReadOnlyList<IReadOnlyList<Point2>> _triangle = new IReadOnlyList<Point2>[]
    {
        new Point2[] { new(0, -1), new(0.866f, 0.5f), new(-0.866f, 0.5f) }
    };

    /// <summary>Provides the triangle's opaque fill color.</summary>
    private readonly SolidColorPaint _paint = new(new Color(255, 190, 65));

    /// <summary>Owns the built-in shader used by the shape batch.</summary>
    private BasicShader? _shader;

    /// <summary>Determines whether rotation is active.</summary>
    private CheckBox? _rotationEnabled;

    /// <summary>Owns the control drawing context.</summary>
    private ControlDrawContext? _draw;

    /// <summary>Provides the matching control layout metrics.</summary>
    private ControlLayoutContext? _layout;

    /// <summary>Stores the current rotation in radians.</summary>
    private float _angle;

    /// <summary>Owns the triangle's rendering resources.</summary>
    private ShapeBatch? _shapeBatch;

    /// <summary>Sets the rotation rate in radians per second.</summary>
    private Slider? _speed;

    /// <summary>Displays the current speed setting.</summary>
    private TextBlock? _speedText;

    /// <summary>Owns the native control tree and its skin.</summary>
    private Workspace? _workspace;

    /// <summary>Creates a Sasogine browser test application.</summary>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="args">Optional command-line arguments.</param>
    public WebAssemblyApp(GameConfiguration configuration, string[]? args = null)
        : base(configuration, args ?? [])
    {
    }

    /// <inheritdoc/>
    protected override void ConfigureApplication(ApplicationConfiguration configuration)
    {
        configuration.StartScene = static _ => new MainScene();
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        base.LoadContent();
        _shader = new BasicShader(GraphicsDevice);
        _shapeBatch = new ShapeBatch(GraphicsDevice);

        IFont font = BuiltInFonts.GetFont(BuiltInFont.Sans, 20f);
        _layout = new ControlLayoutContext(font);
        _draw = new ControlDrawContext(this, font, GraphicsDevice.Viewport.Bounds);

        var root = new Panel { FontSize = 20 };
        var menu = new StackPanel
        {
            Width = 260,
            Margin = new Insets2(24),
            Spacing = 12,
            HorizontalAlignment = LayoutAlignment.Start,
            VerticalAlignment = LayoutAlignment.Start
        };

        menu.Add(new TextBlock { Text = "Sasogine WebAssembly" });
        menu.Add(new TextBlock { Text = "Native Controls + ShapeBatch" });

        _rotationEnabled = new CheckBox
        {
            IsChecked = true,
            Content = new TextBlock { Text = "Rotate triangle" }
        };
        menu.Add(_rotationEnabled);

        _speedText = new TextBlock { Text = "Speed: 1.50 rad/s" };
        menu.Add(_speedText);

        _speed = new Slider { Minimum = 0, Maximum = 4, Value = 1.5f, Height = 32 };
        menu.Add(_speed);

        menu.Add(new Button
        {
            Height = 44,
            Content = new TextBlock { Text = "Reset angle" },
            Command = new Command(_ => _angle = 0f)
        });

        root.Add(menu);
        _workspace = new Workspace(root);
        _workspace.SetSkin(SkinPreset.SachssoftDark);
        _workspace.InitializeGraphics(GraphicsDevice);
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        Rectangle viewport = GraphicsDevice.Viewport.Bounds;

        if (viewport.Width <= 0 || viewport.Height <= 0 || _workspace is null ||
            _layout is null || _speed is null || _rotationEnabled is null || _speedText is null)
        {
            return;
        }

        _workspace.Update(_input, Mouse.GetState(), Keyboard.GetState(), TouchPanel.GetState(),
            viewport, gameTime.ElapsedGameTime, _layout, IsActive);

        float speed = _speed.Value;
        string speedText = $"Speed: {speed:0.00} rad/s";

        if (_speedText.Text != speedText)
            _speedText.Text = speedText;

        if (_rotationEnabled.IsChecked == true)
            _angle = MathHelper.WrapAngle(_angle + speed * (float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        Viewport viewport = GraphicsDevice.Viewport;

        if (viewport.Width <= 0 || viewport.Height <= 0 || _shader is null ||
            _shapeBatch is null || _workspace is null || _draw is null)
        {
            return;
        }

        _camera.ApplyViewport(viewport);
        float radius = Math.Min(viewport.Width, viewport.Height) * 0.2f;
        Matrix transform = Matrix.CreateScale(radius, radius, 1f) *
            Matrix.CreateRotationZ(_angle) *
            Matrix.CreateTranslation(viewport.Width * 0.68f, viewport.Height * 0.55f, 0);

        GraphicsDevice.BlendState = BlendState.AlphaBlend;
        GraphicsDevice.DepthStencilState = DepthStencilState.None;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;

        _shapeBatch.Begin(_shader, _camera);
        _shapeBatch.AddFillPolygon(_triangle, _paint, transform);
        _shapeBatch.End();

        _draw.SetFrameTime(gameTime);
        _workspace.Draw(_draw);
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        _workspace?.Dispose();
        _draw?.Dispose();
        _shapeBatch?.Dispose();
        _shader?.Dispose();
        base.UnloadContent();
    }
}

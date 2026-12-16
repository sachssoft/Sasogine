using FontStashSharp;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Graphics.Text;

internal sealed class FontStashDeviceFonts
{
    private readonly GraphicsDevice _device;
    /// <summary>Stores separate on-demand glyph atlases for supersampled fonts.</summary>
    private readonly Dictionary<FontFace, FontSystem> _preciseSystems = new(ReferenceEqualityComparer.Instance);

    /// <summary>Stores the original on-demand glyph atlases.</summary>
    private readonly Dictionary<FontFace, FontSystem> _systems = new(ReferenceEqualityComparer.Instance);

    internal FontStashDeviceFonts(GraphicsDevice device)
    {
        _device = device;
        device.DeviceResetting += OnDeviceResetting;
        device.Disposing += OnDeviceDisposing;
    }

    /// <summary>Gets or creates the device-owned font system for the requested rasterization mode.</summary>
    /// <param name="face">The source face.</param>
    /// <param name="size">The logical size.</param>
    /// <param name="mode">The rendering mode.</param>
    /// <returns>The cached dynamic font.</returns>
    internal SpriteFontBase GetFont(FontFace face, float size, FontRenderingMode mode)
    {
        bool precise = mode == FontRenderingMode.Precise;
        var systems = precise ? _preciseSystems : _systems;

        if (!systems.TryGetValue(face, out FontSystem? system))
        {
            system = FontStashSharpBackend.CreateSystem(face, precise);
            systems.Add(face, system);
        }

        return system.GetFont(size);
    }

    private void OnDeviceResetting(object? sender, EventArgs e) => Clear();

    private void OnDeviceDisposing(object? sender, EventArgs e)
    {
        _device.DeviceResetting -= OnDeviceResetting;
        _device.Disposing -= OnDeviceDisposing;
        Clear();
    }

    private void Clear()
    {
        foreach (FontSystem system in _systems.Values)
            system.Dispose();
        _systems.Clear();

        foreach (FontSystem system in _preciseSystems.Values)
            system.Dispose();

        _preciseSystems.Clear();
    }
}

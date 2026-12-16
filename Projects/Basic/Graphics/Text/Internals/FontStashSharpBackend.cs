using FontStashSharp;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Sachssoft.Engine.Graphics.Text;

/// <summary>Connects registered faces to the default FontStashSharp implementation.</summary>
internal sealed class FontStashSharpBackend : IFontBackend
{
    /// <summary>Shares the original measurement systems across sized font instances.</summary>
    private static readonly ConditionalWeakTable<FontFace, FontSystem> MeasurementSystems = new();

    /// <summary>Shares measurement systems using doubled glyph resolution.</summary>
    private static readonly ConditionalWeakTable<FontFace, FontSystem> PreciseMeasurementSystems = new();
    private static readonly ConditionalWeakTable<GraphicsDevice, FontStashDeviceFonts> DeviceFonts = new();
    private readonly FontRegistry _registry;

    internal FontStashSharpBackend(FontRegistry? registry = null) => _registry = registry ?? new();

    public void Register(string familyName, FontFace face)
    {
        ArgumentException.ThrowIfNullOrEmpty(familyName);
        ArgumentNullException.ThrowIfNull(face);
        FontFamily? family = _registry.GetFamily(familyName);
        if (family is null)
        {
            _registry.Register(familyName, face);
            return;
        }

        if (family.Faces.Any(existing => existing.WeightDefinition == face.WeightDefinition &&
            existing.StyleDefinition == face.StyleDefinition))
            throw new ArgumentException($"The font family '{familyName}' already contains this weight and style.", nameof(face));

        var updated = new FontFamily(family.Name, [.. family.Faces, face]) { IsMonospaced = family.IsMonospaced };
        _registry.Remove(family.Name);
        _registry.Register(updated);
    }

    public void Register(FontFamily fontFamily) => _registry.Register(fontFamily);

    public IEnumerable<string> GetFamilies() => _registry.FamilyNames;

    public IEnumerable<FontFace> GetFaces() => _registry.GetFaces();

    public FontFamily? GetFamily(string name) => _registry.GetFamily(name);

    public IFont GetFont(FontFace face, float size)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.GetFont(size);
    }

    /// <summary>Gets the shared measurement system for the requested rasterization resolution.</summary>
    /// <param name="face">The source face.</param>
    /// <param name="mode">The requested rendering mode.</param>
    /// <returns>The shared measurement system.</returns>
    internal static FontSystem GetMeasurementSystem(FontFace face, FontRenderingMode mode) =>
        mode == FontRenderingMode.Precise
            ? PreciseMeasurementSystems.GetValue(face, static key => CreateSystem(key, true))
            : MeasurementSystems.GetValue(face, static key => CreateSystem(key, false));

    /// <summary>Gets a device-owned dynamic font at the matching measurement and rasterization resolution.</summary>
    /// <param name="device">The device owning the atlas.</param>
    /// <param name="face">The source face.</param>
    /// <param name="size">The logical size.</param>
    /// <param name="mode">The rendering mode.</param>
    /// <returns>The cached dynamic or resolution-scaled font.</returns>
    internal static SpriteFontBase GetRenderFont(GraphicsDevice device, FontFace face, float size, FontRenderingMode mode)
    {
        ObjectDisposedException.ThrowIf(device.IsDisposed, device);
        return DeviceFonts.GetValue(device, static key => new FontStashDeviceFonts(key)).GetFont(face, size, mode);
    }

    /// <summary>Creates a font system with optional supersampling, without changing global FontStashSharp defaults.</summary>
    /// <param name="face">The source face.</param>
    /// <param name="precise">Whether to rasterize at twice the normal resolution.</param>
    /// <returns>The newly owned font system.</returns>
    internal static FontSystem CreateSystem(FontFace face, bool precise)
    {
        var system = precise ? new FontSystem(new FontSystemSettings { FontResolutionFactor = 2f }) : new FontSystem();
        try
        {
            system.AddFont(face.FontBytes);
            return system;
        }
        catch
        {
            system.Dispose();
            throw;
        }
    }
}

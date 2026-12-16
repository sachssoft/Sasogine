using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Textures;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Reads and writes supported Controls brushes without runtime reflection.</summary>
internal static class SkinBrushSerializer
{
    /// <summary>Validates a brush definition and prepares its factory without creating graphics resources.</summary>
    /// <param name="element">The XML brush definition.</param>
    /// <param name="regions">The named region metadata.</param>
    /// <param name="frames">The declared atlas frames.</param>
    /// <param name="atlases">The declared atlas dimensions and filenames.</param>
    /// <param name="palette">The skin palette containing premultiplied colors.</param>
    /// <returns>Whether textures are needed and the factory for the validated brush.</returns>
    internal static (bool RequiresTextures, Func<TextureRegionRegistry, IReadOnlyDictionary<string, Texture2D>, Brush> Create) Read(
        XElement element, IReadOnlyDictionary<string, SkinRegion> regions,
        IReadOnlyDictionary<(string Atlas, string Frame), PixelBounds2> frames,
        IReadOnlyDictionary<string, (string FileName, string TextureFileName, int Width, int Height)> atlases,
        IReadOnlyDictionary<string, Color> palette)
    {
        if (element.Name.Namespace != XNamespace.None)
            throw new InvalidDataException("A brush definition must be an unqualified XML element.");

        float opacity = (string?)element.Attribute("opacity") is string value
            ? float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture)
            : 1f;

        if (!float.IsFinite(opacity) || opacity < 0f || opacity > 1f)
            throw new InvalidDataException("Brush opacity must be between zero and one.");

        if (element.Name == nameof(SolidColorBrush))
        {
            if (element.HasElements || element.Attribute("region") is not null)
                throw new InvalidDataException("A solid color brush cannot contain a texture region.");

            Color color = ReadColor(Required(element, "color"), palette);
            return (false, (_, _) => new SolidColorBrush(color) { Opacity = opacity });
        }

        if (element.Name != nameof(TextureBrush))
            throw new InvalidDataException($"Unsupported brush type '{element.Name}'.");

        Color tint = (string?)element.Attribute("tint") is string text ? ReadColor(text, palette) : Color.White;
        TextureAlphaMode alphaMode = (string?)element.Attribute("alphaMode") switch
        {
            null or nameof(TextureAlphaMode.Premultiplied) => TextureAlphaMode.Premultiplied,
            nameof(TextureAlphaMode.Straight) => TextureAlphaMode.Straight,
            _ => throw new InvalidDataException("Unknown brush texture alpha mode.")
        };
        string? key = (string?)element.Attribute("region");
        XElement[] sources = element.Elements().ToArray();

        if (key is not null)
        {
            key = ResourceReference.Name(key, "TextureRegion");

            if (sources.Length != 0 || !regions.ContainsKey(key))
                throw new InvalidDataException($"Invalid or unknown brush region '{key}'.");

            return (true, (registry, _) => new TextureBrush(registry[key]) { Opacity = opacity, Tint = tint, AlphaMode = alphaMode });
        }

        if (sources.Length != 1)
            throw new InvalidDataException("A texture brush requires a named region or exactly one inline region.");

        var definition = SkinRegionSerializer.Read(sources[0], frames, atlases);
        return (true, (_, textures) => new TextureBrush(definition.Create(textures)) { Opacity = opacity, Tint = tint, AlphaMode = alphaMode });
    }

    /// <summary>Serializes a supported runtime brush to a skin definition.</summary>
    /// <param name="key">The brush registration key.</param>
    /// <param name="brush">The registered brush.</param>
    /// <param name="findRegion">Resolves a region instance to a named skin region if one exists.</param>
    /// <param name="resolveSource">Resolves an inline region's texture and optional frame reference.</param>
    /// <returns>The serialized brush definition.</returns>
    internal static XElement Write(string key, Brush brush, Func<ITextureRegion, string?> findRegion,
        Func<Texture2D, PixelBounds2, (string Texture, string? Frame)> resolveSource)
    {
        XElement result;

        switch (brush)
        {
            case SolidColorBrush solid:
                result = new XElement(nameof(SolidColorBrush), new XAttribute("key", key),
                    new XAttribute("color", FormatColor(solid.Color)));
                break;

            case TextureBrush texture:
                result = new XElement(nameof(TextureBrush), new XAttribute("key", key),
                    new XAttribute("tint", FormatColor(texture.Tint)),
                    new XAttribute("alphaMode", texture.AlphaMode.ToString()));
                string? region = findRegion(texture.Region);

                if (region is not null)
                    result.SetAttributeValue("region", ResourceReference.Format("TextureRegion", region));
                else
                {
                    XElement source = SkinRegionSerializer.Write("source", texture.Region, resolveSource);
                    source.Attribute("key")?.Remove();
                    result.Add(source);
                }

                break;

            default:
                throw new NotSupportedException($"The brush '{key}' has no skin XML representation.");
        }

        result.SetAttributeValue("opacity", brush.Opacity.ToString("R", CultureInfo.InvariantCulture));
        return result;
    }

    /// <summary>Reads a palette name, straight hexadecimal color or exact premultiplied RGBA bytes.</summary>
    /// <param name="text">The serialized color value.</param>
    /// <param name="palette">The named palette colors.</param>
    /// <returns>The premultiplied color.</returns>
    private static Color ReadColor(string text, IReadOnlyDictionary<string, Color> palette)
    {
        if (ResourceReference.TryParse(text, out string kind, out string name))
        {
            if (kind != "Color" || !palette.TryGetValue(name, out Color referenced))
                throw new InvalidDataException($"Invalid or unknown brush color reference '{text}'.");

            return referenced;
        }

        if (palette.TryGetValue(text, out Color color))
            return color;

        if (!text.Contains(','))
            return ControlSkin.ParseColor(text);

        string[] values = text.Split(',');

        if (values.Length != 4)
            throw new InvalidDataException("Use a palette name, hexadecimal RGBA or four premultiplied color bytes.");

        return new Color(byte.Parse(values[0], CultureInfo.InvariantCulture), byte.Parse(values[1], CultureInfo.InvariantCulture),
            byte.Parse(values[2], CultureInfo.InvariantCulture), byte.Parse(values[3], CultureInfo.InvariantCulture));
    }

    /// <summary>Formats the exact premultiplied color bytes without a lossy alpha conversion.</summary>
    /// <param name="color">The premultiplied color.</param>
    /// <returns>The comma-separated RGBA bytes.</returns>
    private static string FormatColor(Color color) => FormattableString.Invariant($"{color.R},{color.G},{color.B},{color.A}");

    /// <summary>Reads a required, nonempty brush attribute.</summary>
    /// <param name="element">The brush element.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The attribute value.</returns>
    private static string Required(XElement element, string name)
    {
        string? value = (string?)element.Attribute(name);

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException($"Missing or empty brush attribute '{name}'.");

        return value;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Textures;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Reads validated skin region definitions without creating graphics resources.</summary>
internal static class SkinRegionSerializer
{
    /// <summary>Reads a legacy or typed region and prepares its texture-dependent factory.</summary>
    /// <param name="element">The XML region definition.</param>
    /// <param name="frames">The validated atlas frames indexed by atlas key and name.</param>
    /// <returns>The headless metadata and the factory for the corresponding core region.</returns>
    internal static (SkinRegion Metadata, Func<IReadOnlyDictionary<string, Texture2D>, ITextureRegion> Create) Read(
        XElement element, IReadOnlyDictionary<(string Atlas, string Frame), PixelBounds2> frames)
    {
        string type = element.Name.LocalName;

        if (element.Name.Namespace != XNamespace.None || element.HasElements)
            throw new InvalidDataException("A skin region must be an unqualified element with attributes.");

        if (type is nameof(MultiThreePatchTextureRegion) or nameof(MultiNinePatchTextureRegion))
            return ReadMulti(element, frames, type);

        var source = ResolveFrame(Required(element, "frame"), frames);
        PixelInsets2 insets = PixelInsets2.Zero;
        StretchMode stretch = StretchMode.Fill;
        RepeatMode repeat = RepeatMode.None;
        Orientation orientation = Orientation.Horizontal;
        int start = 0;
        int end = 0;
        string mode = type;

        switch (type)
        {
            case "Region":
                mode = Required(element, "mode");
                insets = ReadInsets(Required(element, "slice"), source.Bounds);

                if (mode is not ("Fixed" or "Stretch" or "Tile" or "NineSlice" or "NineSliceRepeat"))
                    throw new InvalidDataException("Unknown legacy skin region mode.");

                break;

            case nameof(TextureRegion):
                break;

            case nameof(StretchTextureRegion):
                stretch = ReadStretch(element);
                break;

            case nameof(TileTextureRegion):
                repeat = ReadRepeat(element, RepeatMode.RepeatXY);
                break;

            case nameof(SingleThreePatchTextureRegion):
                orientation = ReadOrientation(element);
                repeat = ReadRepeat(element);
                start = ReadInt(Required(element, "start"));
                end = ReadInt(Required(element, "end"));
                int length = orientation == Orientation.Horizontal ? source.Bounds.Width : source.Bounds.Height;

                if (start < 0 || end < 0 || (long)start + end >= length)
                    throw new InvalidDataException("Three-patch extents must leave a positive center.");

                break;

            case nameof(SingleNinePatchTextureRegion):
                insets = ReadInsets(Required(element, "insets"), source.Bounds);
                repeat = ReadRepeat(element);
                break;

            default:
                throw new InvalidDataException($"Unknown skin region type '{type}'.");
        }

        return (new SkinRegion(source.Bounds, mode, insets), textures =>
        {
            Texture2D texture = textures[source.Atlas];
            PixelBounds2 bounds = source.Bounds;
            return mode switch
            {
                "Fixed" => new StretchTextureRegion(texture, bounds, StretchMode.Uniform),
                "Stretch" or nameof(TextureRegion) => new TextureRegion(texture, bounds),
                "Tile" => new TileTextureRegion(texture, bounds),
                "NineSlice" => new SingleNinePatchTextureRegion(texture, bounds, insets),
                "NineSliceRepeat" => new SingleNinePatchTextureRegion(texture, bounds, insets, RepeatMode.RepeatXY),
                nameof(StretchTextureRegion) => new StretchTextureRegion(texture, bounds, stretch),
                nameof(TileTextureRegion) => new TileTextureRegion(texture, bounds, repeat),
                nameof(SingleThreePatchTextureRegion) => new SingleThreePatchTextureRegion(texture, bounds, orientation, start, end, repeat),
                nameof(SingleNinePatchTextureRegion) => new SingleNinePatchTextureRegion(texture, bounds, insets, repeat),
                _ => throw new InvalidDataException("Unknown skin region type.")
            };
        });
    }

    /// <summary>Reads a composite region and validates all fixed border dimensions before texture loading.</summary>
    /// <param name="element">The composite definition.</param>
    /// <param name="frames">The validated frame lookup.</param>
    /// <param name="type">The concrete composite region type.</param>
    /// <returns>The headless metadata and texture-dependent composite factory.</returns>
    private static (SkinRegion Metadata, Func<IReadOnlyDictionary<string, Texture2D>, ITextureRegion> Create) ReadMulti(
        XElement element, IReadOnlyDictionary<(string Atlas, string Frame), PixelBounds2> frames, string type)
    {
        bool three = type == nameof(MultiThreePatchTextureRegion);
        string[] names = three
            ? ["start", "center", "end"]
            : ["topLeft", "top", "topRight", "left", "center", "right", "bottomLeft", "bottom", "bottomRight"];
        var parts = new (string Atlas, PixelBounds2 Bounds)?[names.Length];

        for (int i = 0; i < names.Length; i++)
        {
            if ((string?)element.Attribute(names[i]) is string frame)
                parts[i] = ResolveFrame(frame, frames);
        }

        Orientation orientation = three ? ReadOrientation(element) : Orientation.Horizontal;
        RepeatMode repeat = ReadRepeat(element);
        PixelInsets2 insets = three ? PixelInsets2.Zero : new PixelInsets2(
            FixedExtent(parts, 0, 3, 6, true), FixedExtent(parts, 0, 1, 2, false),
            FixedExtent(parts, 2, 5, 8, true), FixedExtent(parts, 6, 7, 8, false));

        return (new SkinRegion(Rectangle.Empty, type, insets), textures =>
        {
            var regions = new TextureRegion?[parts.Length];

            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] is { } part)
                    regions[i] = new TextureRegion(textures[part.Atlas], part.Bounds);
            }

            return three
                ? new MultiThreePatchTextureRegion(regions[0], regions[1], regions[2], orientation, repeat)
                : new MultiNinePatchTextureRegion(regions[0], regions[1], regions[2], regions[3], regions[4],
                    regions[5], regions[6], regions[7], regions[8], repeat);
        });
    }

    /// <summary>Resolves an unqualified primary-atlas frame or a qualified atlas-key:frame reference.</summary>
    /// <param name="reference">The frame reference from the skin manifest.</param>
    /// <param name="frames">The validated frame lookup.</param>
    /// <returns>The atlas key and source pixel bounds.</returns>
    private static (string Atlas, PixelBounds2 Bounds) ResolveFrame(string reference,
        IReadOnlyDictionary<(string Atlas, string Frame), PixelBounds2> frames)
    {
        if (frames.TryGetValue(("default", reference), out PixelBounds2 primary))
            return ("default", primary);

        int separator = reference.IndexOf(':');

        if (separator > 0 && separator < reference.Length - 1)
        {
            string atlas = reference[..separator];

            if (frames.TryGetValue((atlas, reference[(separator + 1)..]), out PixelBounds2 bounds))
                return (atlas, bounds);
        }

        throw new InvalidDataException($"Unknown atlas frame '{reference}'.");
    }

    /// <summary>Checks that present patches share a fixed border dimension.</summary>
    /// <param name="parts">The nine source patches.</param>
    /// <param name="first">The first patch index.</param>
    /// <param name="second">The second patch index.</param>
    /// <param name="third">The third patch index.</param>
    /// <param name="horizontal">Whether to compare widths rather than heights.</param>
    /// <returns>The common dimension, or zero when all three patches are omitted.</returns>
    private static int FixedExtent((string Atlas, PixelBounds2 Bounds)?[] parts, int first, int second, int third, bool horizontal)
    {
        int a = Extent(parts[first], horizontal);
        int b = Extent(parts[second], horizontal);
        int c = Extent(parts[third], horizontal);
        int max = Math.Max(a, Math.Max(b, c));

        if ((a != 0 && a != max) || (b != 0 && b != max) || (c != 0 && c != max))
            throw new InvalidDataException("Sections in the same fixed border must have matching source extents.");

        return max;
    }

    /// <summary>Gets the source extent of an optional patch along one axis.</summary>
    /// <param name="part">The optional patch.</param>
    /// <param name="horizontal">Whether to return the width.</param>
    /// <returns>The source extent, or zero for an omitted patch.</returns>
    private static int Extent((string Atlas, PixelBounds2 Bounds)? part, bool horizontal)
        => part is { } p ? horizontal ? p.Bounds.Width : p.Bounds.Height : 0;

    /// <summary>Reads four nonnegative insets that leave a positive source center.</summary>
    /// <param name="value">The comma-separated left, top, right and bottom values.</param>
    /// <param name="bounds">The source frame.</param>
    /// <returns>The validated insets.</returns>
    private static PixelInsets2 ReadInsets(string value, PixelBounds2 bounds)
    {
        string[] pieces = value.Split(',');

        if (pieces.Length != 4)
            throw new InvalidDataException("A slice requires four comma-separated insets.");

        int left = ReadInt(pieces[0]);
        int top = ReadInt(pieces[1]);
        int right = ReadInt(pieces[2]);
        int bottom = ReadInt(pieces[3]);

        if (left < 0 || top < 0 || right < 0 || bottom < 0 ||
            (long)left + right >= bounds.Width || (long)top + bottom >= bounds.Height)
            throw new InvalidDataException("Insets must leave a positive source center.");

        return new PixelInsets2(left, top, right, bottom);
    }

    /// <summary>Reads the optional stretch mode using the existing core enum names.</summary>
    /// <param name="element">The region definition.</param>
    /// <returns>The selected mode, defaulting to Fill.</returns>
    private static StretchMode ReadStretch(XElement element) => (string?)element.Attribute("stretchMode") switch
    {
        null or nameof(StretchMode.Fill) => StretchMode.Fill,
        nameof(StretchMode.None) => StretchMode.None,
        nameof(StretchMode.Uniform) => StretchMode.Uniform,
        nameof(StretchMode.UniformToFill) => StretchMode.UniformToFill,
        _ => throw new InvalidDataException("Unknown stretch mode.")
    };

    /// <summary>Reads the optional repeat mode using the existing core enum names.</summary>
    /// <param name="element">The region definition.</param>
    /// <param name="fallback">The default mode when the attribute is omitted.</param>
    /// <returns>The selected repeat mode.</returns>
    private static RepeatMode ReadRepeat(XElement element, RepeatMode fallback = RepeatMode.None)
        => (string?)element.Attribute("repeatMode") switch
        {
            null => fallback,
            nameof(RepeatMode.None) => RepeatMode.None,
            nameof(RepeatMode.RepeatX) => RepeatMode.RepeatX,
            nameof(RepeatMode.RepeatY) => RepeatMode.RepeatY,
            nameof(RepeatMode.RepeatXY) => RepeatMode.RepeatXY,
            _ => throw new InvalidDataException("Unknown repeat mode.")
        };

    /// <summary>Reads the required primary patch orientation.</summary>
    /// <param name="element">The region definition.</param>
    /// <returns>The horizontal or vertical axis.</returns>
    private static Orientation ReadOrientation(XElement element) => Required(element, "orientation") switch
    {
        nameof(Orientation.Horizontal) => Orientation.Horizontal,
        nameof(Orientation.Vertical) => Orientation.Vertical,
        _ => throw new InvalidDataException("Unknown patch orientation.")
    };

    /// <summary>Reads an invariant integer from a manifest attribute.</summary>
    /// <param name="value">The attribute text.</param>
    /// <returns>The parsed integer.</returns>
    private static int ReadInt(string value) => int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);

    /// <summary>Reads a required, nonempty attribute.</summary>
    /// <param name="element">The source XML element.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The attribute value.</returns>
    private static string Required(XElement element, string name)
    {
        string? value = (string?)element.Attribute(name);

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException($"Missing or empty XML attribute '{name}'.");

        return value;
    }
}

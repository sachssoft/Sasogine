using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Graphics.Textures;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace Sachssoft.Engine.Controls.Styling;
/// <summary>
/// Holds the visual resources and style values for a set of controls.
/// Skins created by the loading methods own their atlas texture.
/// </summary>
public sealed class ControlSkin : IDisposable
{
    private const string EmbeddedSkinPrefix = "Sachssoft.Sasogine.Controls.Skins.";

    /// <summary>Tracks the original runtime instances of declared skin regions.</summary>
    private readonly Dictionary<string, ITextureRegion> _attachedDefinitions = new(StringComparer.Ordinal);

    /// <summary>Stores declared atlas metadata by case-sensitive atlas key.</summary>
    private readonly Dictionary<string, (string FileName, string TextureFileName, int Width, int Height)> _atlases = new(StringComparer.Ordinal);

    /// <summary>Stores validated brush factories and whether they require attached textures.</summary>
    private readonly Dictionary<string, (bool RequiresTextures, Func<TextureRegionRegistry, IReadOnlyDictionary<string, Texture2D>, Brush> Create)> _brushFactories = new(StringComparer.Ordinal);

    /// <summary>Stores validated frame references for runtime region serialization.</summary>
    private readonly Dictionary<(string Atlas, string Frame), PixelBounds2> _frames = new();

    /// <summary>Stores graphics-independent factories for the validated region definitions.</summary>
    private readonly Dictionary<string, Func<IReadOnlyDictionary<string, Texture2D>, ITextureRegion>> _regionFactories = new(StringComparer.Ordinal);

    private readonly Dictionary<string, SkinRegion> _regions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, Dictionary<string, (string Key, bool IsBrush)>>> _parts = new(StringComparer.Ordinal);
    private readonly List<(string Key, string? Base, List<(string Key, string Value)> Values)> _styles = new();
    private readonly Dictionary<string, Color> _palette = new(StringComparer.Ordinal);
    /// <summary>Retains the validated manifest for lossless definition serialization.</summary>
    private readonly XElement _manifest;

    /// <summary>Tracks the attached atlas textures.</summary>
    private Dictionary<string, Texture2D> _textures = new(StringComparer.Ordinal);

    /// <summary>Indicates whether any declared skin part references a brush.</summary>
    private bool _hasBrushParts;

    private bool _ownsTexture, _disposed;

    /// <summary>Creates a skin from its validated manifest.</summary>
    /// <param name="manifest">The skin manifest.</param>
    private ControlSkin(XElement manifest)
    {
        _manifest = new XElement(manifest);
    }

    /// <summary>
    /// Gets the optional atlas texture; null permits headless validation.
    /// </summary>
    public Texture2D? Texture { get; private set; }
    /// <summary>
    /// Gets the number of region definitions in the loaded manifest.
    /// </summary>
    public int RegionCount => _regions.Count;

    /// <summary>Gets named skin brushes. Texture brushes become available when textures are attached.</summary>
    public BrushRegistry Brushes
    {
        get;
    } = new();

    /// <summary>Gets the runtime regions created from the skin definitions when an atlas is attached.</summary>
    /// <remarks>The skin owns loaded atlas textures. Attaching a replacement atlas rebuilds these entries.</remarks>
    public TextureRegionRegistry TextureRegions
    {
        get;
    } = new();

    /// <summary>
    /// Gets validated region metadata. Composite regions have an empty source rectangle.
    /// </summary>
    public SkinRegion this[string key] => _regions[key];
    /// <summary>
    /// Gets the name declared by the skin.
    /// </summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>
    /// Gets the validated atlas filename declared by the skin.
    /// </summary>
    public string AtlasFileName { get; private set; } = string.Empty;
    /// <summary>
    /// Gets the validated texture filename declared by the atlas.
    /// </summary>
    public string TextureFileName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets a named palette color.
    /// </summary>
    public Color GetColor(string name) => _palette[name];
    /// <summary>
    /// Attempts to resolve a named palette color.
    /// </summary>
    public bool TryGetColor(string name, out Color color) => _palette.TryGetValue(name, out color);

    /// <summary>
    /// Loads a built-in skin and its atlas directly from the Controls assembly.
    /// </summary>
    /// <param name="device">The graphics device used to create the atlas texture.</param>
    /// <param name="preset">The built-in skin to load. Defaults to Sachssoft Dark.</param>
    /// <returns>A skin that owns its texture and must be disposed by the caller.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="device"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="preset"/> is undefined.</exception>
    /// <exception cref="FileNotFoundException">A required embedded resource is missing.</exception>
    public static ControlSkin LoadEmbedded(GraphicsDevice device, SkinPreset preset = SkinPreset.SachssoftDark)
    {
        ArgumentNullException.ThrowIfNull(device);
        string skinFileName = preset switch
        {
            SkinPreset.Default or SkinPreset.SachssoftDark => "sachssoft_dark.skin.xml",
            SkinPreset.SachssoftLight => "sachssoft_light.skin.xml",
            SkinPreset.SachssoftModern => "sachssoft_modern.skin.xml",
            SkinPreset.SachssoftFuturistic => "sachssoft_futuristic.skin.xml",
            SkinPreset.SachssoftMedieval => "sachssoft_medieval.skin.xml",
            _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, "Unknown skin preset.")
        };

        return LoadCore(device, skinFileName, OpenEmbeddedSkinFile);
    }

    private static Stream OpenEmbeddedSkinFile(string fileName)
    {
        string resourceName = EmbeddedSkinPrefix + fileName;
        return typeof(ControlSkin).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException("Embedded control skin resource was not found.", resourceName);
    }

    /// <summary>
    /// Loads the single skin manifest in a folder using premultiplied atlas pixels.
    /// </summary>
    public static ControlSkin Load(GraphicsDevice device, string directory)
    {
        ArgumentNullException.ThrowIfNull(device);
        string[] manifests = Directory.GetFiles(directory, "*.skin.xml");
        if (manifests.Length != 1)
            throw new InvalidDataException("The folder must contain exactly one skin manifest. Use the explicit filename overload for multiple manifests.");
        return Load(device, directory, Path.GetFileName(manifests[0]));
    }

    /// <summary>
    /// Loads a selected skin manifest and its declared atlas and texture from one folder.
    /// </summary>
    public static ControlSkin Load(GraphicsDevice device, string directory, string skinFileName)
    {
        ArgumentNullException.ThrowIfNull(device);
        return LoadCore(device, SafeFileName(skinFileName), fileName => File.OpenRead(Path.Combine(directory, fileName)));
    }

    private static ControlSkin LoadCore(GraphicsDevice device, string skinFileName, Func<string, Stream> open)
    {
        XElement document;
        using (var stream = open(skinFileName))
            document = ReadRoot(stream);
        ControlSkin skin = ReadCore(document, open);
        var textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        try
        {
            foreach (var atlas in skin._atlases)
            {
                using Stream textureStream = open(atlas.Value.TextureFileName);
                textures.Add(atlas.Key, Texture2D.FromStream(device, textureStream));
            }

            skin.AttachTextures(textures, true);
            return skin;
        }
        catch
        {
            foreach (Texture2D texture in textures.Values)
                texture.Dispose();

            skin.Dispose();
            throw;
        }
    }

    private static string SafeFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.Contains('/') || name.Contains('\\') || name.Contains(':') || name.EndsWith(' ') || name.EndsWith('.') || Path.IsPathRooted(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException("Skin resources must use filenames inside their skin folder.");
        return name;
    }

    private static XElement ReadRoot(Stream stream)
    {
        using XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4_000_000, CloseInput = false });
        return XDocument.Load(reader).Root ?? throw new InvalidDataException("XML root is missing.");
    }

    /// <summary>
    /// Reads explicit skin and atlas metadata with DTDs disabled.
    /// </summary>
    public static ControlSkin Read(Stream skinStream, Stream atlasStream)
    {
        XElement document = ReadRoot(skinStream);

        if (document.Element("Atlases")?.HasElements == true)
            throw new InvalidDataException("Use the atlas resolver overload for skins with additional atlases.");

        return ReadCore(document, ReadRoot(atlasStream), null);
    }

    /// <summary>Reads a skin and all declared atlas metadata without requiring a graphics device.</summary>
    /// <param name="skinStream">The caller-owned skin manifest stream.</param>
    /// <param name="openAtlas">Opens a declared atlas XML filename; each returned stream is disposed after reading.</param>
    /// <returns>A skin with validated definitions and no attached textures.</returns>
    public static ControlSkin Read(Stream skinStream, Func<string, Stream> openAtlas)
    {
        ArgumentNullException.ThrowIfNull(openAtlas);
        return ReadCore(ReadRoot(skinStream), openAtlas);
    }

    /// <summary>Writes the validated skin manifest, including all atlas, region, palette and style definitions.</summary>
    /// <param name="stream">The caller-owned destination stream.</param>
    /// <remarks>When textures are attached, this includes the current skin registry's supported runtime
    /// regions. Source rectangles must lie within declared atlas textures. Unchanged definitions retain their
    /// original XML syntax. Application overrides in UIRegistry are not part of the skin.
    /// Referenced atlas XML and PNG files remain separate resources.</remarks>
    public void Write(Stream stream)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(stream);
        var document = new XElement(_manifest);

        if (_textures.Count > 0)
        {
            XElement? previous = document.Element("Regions");
            var definitions = new XElement("Regions");

            foreach (string key in TextureRegions.Keys)
            {
                XElement current = SkinRegionSerializer.Write(key, TextureRegions[key], ResolveSourceReference);
                SkinRegionSerializer.Read(current, _frames, _atlases);

                if (_regionFactories.TryGetValue(key, out var factory))
                {
                    XElement original = SkinRegionSerializer.Write(key, factory(_textures), ResolveSourceReference);
                    XElement? originalElement = previous?.Elements().FirstOrDefault(e => (string?)e.Attribute("key") == key);

                    if (originalElement is not null && XNode.DeepEquals(current, original))
                        current = new XElement(originalElement);
                }

                definitions.Add(current);
            }

            foreach (var style in _parts.Values)
            {
                foreach (var part in style.Values)
                {
                    foreach (var key in part.Values)
                    {
                        if (!key.IsBrush && !TextureRegions.TryGet(key.Key, out _))
                            throw new InvalidDataException($"A style references the removed texture region '{key.Key}'.");
                    }
                }
            }

            if (previous is null)
                document.Add(definitions);
            else
                previous.ReplaceWith(definitions);
        }

        WriteBrushes(document);
        new XDocument(document).Save(stream);
    }

    /// <summary>Writes current brushes and retains pending texture brush definitions in headless skins.</summary>
    /// <param name="document">The manifest copy being serialized.</param>
    private void WriteBrushes(XElement document)
    {
        XElement? previous = document.Element("Brushes");
        var definitions = new XElement("Brushes");
        var written = new HashSet<string>(StringComparer.Ordinal);

        foreach (string key in Brushes.Keys)
        {
            Brush brush = Brushes[key];

            if (_textures.Count == 0 && brush is TextureBrush)
                throw new InvalidOperationException("Attach the skin textures before writing runtime texture brushes.");

            XElement current = SkinBrushSerializer.Write(key, brush, FindRegionReference, ResolveSourceReference);
            XElement? originalElement = previous?.Elements().FirstOrDefault(e => (string?)e.Attribute("key") == key);

            if (originalElement is not null && _brushFactories.TryGetValue(key, out var factory) && !factory.RequiresTextures)
            {
                XElement original = SkinBrushSerializer.Write(key, factory.Create(TextureRegions, _textures), FindRegionReference, ResolveSourceReference);

                if (XNode.DeepEquals(current, original))
                    current = new XElement(originalElement);
            }

            definitions.Add(current);
            written.Add(key);
        }

        if (_textures.Count == 0 && previous is not null)
        {
            foreach (XElement element in previous.Elements())
            {
                string key = Required(element, "key");

                if (!written.Contains(key) && _brushFactories[key].RequiresTextures)
                {
                    definitions.Add(new XElement(element));
                    written.Add(key);
                }
            }
        }

        foreach (var style in _parts.Values)
        {
            foreach (var part in style.Values)
            {
                foreach (var resource in part.Values)
                {
                    if (resource.IsBrush && !written.Contains(resource.Key))
                        throw new InvalidDataException($"A style references the removed brush '{resource.Key}'.");
                }
            }
        }

        foreach (var style in _styles)
            foreach (var value in style.Values)
                if (ResourceReference.TryParse(value.Value, out string kind, out string name) && kind == "Brush" &&
                    _brushFactories.ContainsKey(name) && !written.Contains(name))
                    throw new InvalidDataException($"A style references the removed brush '{name}'.");

        if (previous is not null)
            previous.ReplaceWith(definitions);
        else if (definitions.HasElements)
            document.Add(definitions);
    }

    /// <summary>Finds a named skin region by reference identity.</summary>
    /// <param name="region">The runtime region borrowed by a texture brush.</param>
    /// <returns>The region key, or null when an inline definition is required.</returns>
    private string? FindRegionReference(ITextureRegion region)
    {
        foreach (string key in TextureRegions.Keys)
        {
            if (ReferenceEquals(TextureRegions[key], region))
                return key;
        }

        return null;
    }

    /// <summary>Resolves an attached texture and source bounds for manifest serialization.</summary>
    /// <param name="texture">The attached atlas texture.</param>
    /// <param name="bounds">The source rectangle in pixels.</param>
    /// <returns>The atlas key and a named frame if a matching unambiguous frame exists.</returns>
    private (string Texture, string? Frame) ResolveSourceReference(Texture2D texture, PixelBounds2 bounds)
    {
        if (bounds.X < 0 || bounds.Y < 0 || bounds.Width <= 0 || bounds.Height <= 0 ||
            (long)bounds.X + bounds.Width > texture.Width || (long)bounds.Y + bounds.Height > texture.Height)
            throw new InvalidDataException("The source bounds lie outside the attached texture.");

        foreach (var entry in _frames)
        {
            if (!ReferenceEquals(_textures[entry.Key.Atlas], texture) || !entry.Value.Equals(bounds))
                continue;

            if (entry.Key.Atlas == "default")
                return (entry.Key.Atlas, entry.Key.Frame);

            string reference = $"{entry.Key.Atlas}:{entry.Key.Frame}";

            if (!_frames.ContainsKey(("default", reference)))
                return (entry.Key.Atlas, reference);
        }

        foreach (var entry in _textures)
        {
            if (ReferenceEquals(entry.Value, texture))
                return (entry.Key, null);
        }

        throw new InvalidDataException("The region uses a texture not declared by this skin.");
    }

    /// <summary>Gets the validated metadata for a declared region, including unattached skins.</summary>
    /// <param name="key">The region name.</param>
    /// <returns>The region metadata, or null if not declared.</returns>
    internal SkinRegion? FindMetadata(string key) => _regions.TryGetValue(key, out var region) ? region : null;

    /// <summary>Resolves metadata only for an unchanged registration identity from the loaded manifest.</summary>
    /// <param name="key">The region name.</param>
    /// <param name="region">The resolved runtime region.</param>
    /// <returns>The manifest metadata if the instance was created from it; otherwise null.</returns>
    internal SkinRegion? FindMetadata(string key, ITextureRegion region)
        => _attachedDefinitions.TryGetValue(key, out var original) && ReferenceEquals(original, region)
            ? FindMetadata(key)
            : null;

    /// <summary>Gets whether any attached atlas texture has been disposed.</summary>
    internal bool HasDisposedTexture() => _textures.Values.Any(texture => texture.IsDisposed);

    /// <summary>Reads the primary atlas before validating the skin and its additional atlases.</summary>
    /// <param name="document">The skin manifest.</param>
    /// <param name="openAtlas">Opens an atlas metadata file.</param>
    /// <returns>The validated, unattached skin.</returns>
    private static ControlSkin ReadCore(XElement document, Func<string, Stream> openAtlas)
    {
        using Stream primary = openAtlas(SafeFileName(Required(document, "atlas")));
        return ReadCore(document, ReadRoot(primary), openAtlas);
    }

    /// <summary>Validates the atlas and region metadata, palette, and style references.</summary>
    /// <param name="document">The skin manifest.</param>
    /// <param name="atlas">The primary atlas XML.</param>
    /// <param name="openAtlas">The optional resolver for additional atlas files.</param>
    /// <returns>The validated, unattached skin.</returns>
    private static ControlSkin ReadCore(XElement document, XElement atlas, Func<string, Stream>? openAtlas)
    {
        if (document.Name != "UiSkin")
            throw new InvalidDataException("Unexpected skin root.");

        var skin = new ControlSkin(document)
        {
            Name = Required(document, "name"),
            AtlasFileName = SafeFileName(Required(document, "atlas"))
        };
        var frames = skin._frames;
        skin.ReadAtlas("default", skin.AtlasFileName, atlas, frames);
        skin.TextureFileName = skin._atlases["default"].TextureFileName;

        foreach (XElement entry in document.Element("Atlases")?.Elements() ?? Array.Empty<XElement>())
        {
            if (entry.Name != "Atlas" || openAtlas is null)
                throw new InvalidDataException("Invalid additional atlas declaration.");

            string key = Required(entry, "key");
            string fileName = SafeFileName(Required(entry, "file"));

            if (string.IsNullOrWhiteSpace(key) || key.Contains(':') || skin._atlases.ContainsKey(key))
                throw new InvalidDataException($"Invalid or duplicate atlas key '{key}'.");

            using Stream stream = openAtlas(fileName);
            skin.ReadAtlas(key, fileName, ReadRoot(stream), frames);
        }

        foreach (XElement color in document.Element("Palette")?.Elements("Color") ?? Array.Empty<XElement>())
            skin._palette.Add(Required(color, "name"), ParseColor(Required(color, "value")));

        foreach (XElement region in document.Element("Regions")?.Elements() ?? Array.Empty<XElement>())
        {
            string key = Required(region, "key");

            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidDataException("A region key must not be empty.");

            var definition = SkinRegionSerializer.Read(region, frames, skin._atlases);
            skin._regions.Add(key, definition.Metadata);
            skin._regionFactories.Add(key, definition.Create);
        }

        foreach (XElement brush in document.Element("Brushes")?.Elements() ?? Array.Empty<XElement>())
        {
            string key = Required(brush, "key");

            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidDataException("A brush key must not be empty.");

            var definition = SkinBrushSerializer.Read(brush, skin._regions, frames, skin._atlases, skin._palette);
            skin._brushFactories.Add(key, definition);

            if (!definition.RequiresTextures)
                skin.Brushes.Register(key, definition.Create(skin.TextureRegions, skin._textures));
        }

        foreach (XElement style in document.Element("Styles")?.Elements("Style") ?? Array.Empty<XElement>())
        {
            string key = Required(style, "key");
            var parts = new Dictionary<string, Dictionary<string, (string Key, bool IsBrush)>>(StringComparer.Ordinal);
            var values = new List<(string, string)>();
            foreach (XElement value in style.Elements("Value"))
                values.Add((Required(value, "property"), Required(value, "value")));
            foreach (XElement part in style.Elements("Part"))
            {
                var states = new Dictionary<string, (string Key, bool IsBrush)>(StringComparer.Ordinal);
                foreach (XElement state in part.Elements("State"))
                {
                    string? region = (string?)state.Attribute("region");
                    string? brush = (string?)state.Attribute("brush");
                    string? value = (string?)state.Attribute("value");

                    if (value is not null)
                    {
                        if (region is not null || brush is not null ||
                            !ResourceReference.TryParse(value, out string kind, out string name))
                            throw new InvalidDataException("A state value must contain one typed resource reference.");

                        if (kind == "TextureRegion")
                            region = name;
                        else if (kind == "Brush")
                            brush = name;
                        else
                            throw new InvalidDataException($"Unsupported skin state reference '{kind}'.");
                    }
                    else
                    {
                        if (region is not null)
                            region = ResourceReference.Name(region, "TextureRegion");

                        if (brush is not null)
                            brush = ResourceReference.Name(brush, "Brush");
                    }

                    if ((region is null) == (brush is null))
                        throw new InvalidDataException("A skin state must reference exactly one region or brush.");

                    if ((region is not null && !skin._regions.ContainsKey(region)) ||
                        (brush is not null && !skin._brushFactories.ContainsKey(brush)))
                        throw new InvalidDataException("Unknown skin state resource.");

                    states.Add(Required(state, "name"), (region ?? brush!, brush is not null));
                    skin._hasBrushParts |= brush is not null;
                }

                parts.Add(Required(part, "name"), states);
            }

            skin._parts.Add(key, parts);
            string? parent = (string?)style.Attribute("basedOn");
            skin._styles.Add((key, parent is null ? null : ResourceReference.Name(parent, "Style"), values));
        }

        var graph = new StyleRegistry();
        foreach (var style in skin._styles)
            graph.Register(style.Key, new Style { BasedOn = style.Base });
        foreach (var style in skin._styles)
            graph.Validate(style.Key);
        return skin;
    }

    /// <summary>Validates an atlas and adds its unrotated frames to the shared lookup.</summary>
    /// <param name="key">The atlas key.</param>
    /// <param name="fileName">The atlas XML filename.</param>
    /// <param name="atlas">The atlas metadata.</param>
    /// <param name="frames">The destination frame lookup.</param>
    private void ReadAtlas(string key, string fileName, XElement atlas,
        Dictionary<(string Atlas, string Frame), PixelBounds2> frames)
    {
        if (atlas.Name != "TextureAtlas")
            throw new InvalidDataException("Unexpected atlas root.");

        int width = Int(atlas, "width");
        int height = Int(atlas, "height");

        if (width <= 0 || height <= 0)
            throw new InvalidDataException("Invalid atlas dimensions.");

        _atlases.Add(key, (fileName, SafeFileName(Required(atlas, "imagePath")), width, height));

        foreach (XElement entry in atlas.Elements("sprite"))
        {
            int x = Int(entry, "x");
            int y = Int(entry, "y");
            int w = Int(entry, "w");
            int h = Int(entry, "h");

            if (x < 0 || y < 0 || w <= 0 || h <= 0 ||
                (long)x + w > width || (long)y + h > height || (string?)entry.Attribute("r") == "y")
                throw new InvalidDataException("Invalid or rotated atlas region.");

            string frame = Required(entry, "n");

            if (string.IsNullOrWhiteSpace(frame))
                throw new InvalidDataException("An atlas frame must have a name.");

            frames.Add((key, frame), new PixelBounds2(x, y, w, h));
        }
    }

    /// <summary>Attaches the primary texture to a skin that declares only one atlas.</summary>
    /// <param name="texture">The matching atlas texture.</param>
    /// <param name="ownsTexture">Whether the skin owns and disposes the texture.</param>
    public void AttachTexture(Texture2D texture, bool ownsTexture = false)
    {
        ArgumentNullException.ThrowIfNull(texture);

        if (_atlases.Count != 1)
            throw new InvalidOperationException("Use AttachTextures for skins with additional atlases.");

        AttachTextures(new Dictionary<string, Texture2D>(StringComparer.Ordinal) { ["default"] = texture }, ownsTexture);
    }

    /// <summary>Attaches all declared atlas textures and instantiates the validated core texture regions.</summary>
    /// <param name="textures">The textures keyed by atlas name, including the primary key default.</param>
    /// <param name="ownsTextures">Whether the skin owns the supplied textures; borrowed textures remain caller-owned.</param>
    /// <remarks>All inputs and region factories are validated before replacing an existing texture set. Solid and custom
    /// brushes retain their identity. Texture brushes are rebound through their serializable skin definitions.</remarks>
    public void AttachTextures(IReadOnlyDictionary<string, Texture2D> textures, bool ownsTextures = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(textures);
        var attached = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        if (textures.Count != _atlases.Count)
            throw new ArgumentException("Supply exactly the declared atlas textures.", nameof(textures));

        foreach (var entry in _atlases)
        {
            if (!textures.TryGetValue(entry.Key, out Texture2D? texture) || texture is null ||
                texture.IsDisposed || texture.Width != entry.Value.Width || texture.Height != entry.Value.Height)
                throw new ArgumentException($"Missing or incompatible atlas texture '{entry.Key}'.", nameof(textures));

            attached.Add(entry.Key, texture);
        }

        GraphicsDevice device = attached["default"].GraphicsDevice;

        if (attached.Values.Any(texture => !ReferenceEquals(texture.GraphicsDevice, device)))
            throw new ArgumentException("All atlas textures must belong to the same graphics device.", nameof(textures));

        var regions = new TextureRegionRegistry();

        foreach (var entry in _regionFactories)
            regions.Register(entry.Key, entry.Value(attached));

        var brushes = new BrushRegistry();

        // Preserve borrowed and mutable colors. Rebind existing texture brushes using their current
        // serializable definition before any old atlas texture can be disposed.
        foreach (var entry in Brushes.Keys)
        {
            Brush brush = Brushes[entry];
            if (brush is TextureBrush)
            {
                XElement definition = SkinBrushSerializer.Write(entry, brush, FindRegionReference, ResolveSourceReference);
                var factory = SkinBrushSerializer.Read(definition, _regions, _frames, _atlases, _palette);
                brush = factory.Create(regions, attached);
            }
            brushes.Register(entry, brush);
        }

        // Texture definitions are pending only until the initial device attachment.
        if (_textures.Count == 0)
            foreach (var entry in _brushFactories)
                if (entry.Value.RequiresTextures && !brushes.TryGet(entry.Key, out _))
                    brushes.Register(entry.Key, entry.Value.Create(regions, attached));

        if (_ownsTexture)
        {
            var retained = new HashSet<Texture2D>(attached.Values);

            foreach (Texture2D previous in new HashSet<Texture2D>(_textures.Values))
            {
                if (!retained.Contains(previous))
                    previous.Dispose();
            }
        }

        _textures = attached;
        Texture = attached["default"];
        _ownsTexture = ownsTextures;
        TextureRegions.ReplaceLocal(regions);
        Brushes.ReplaceLocal(brushes);
        _attachedDefinitions.Clear();

        foreach (string key in regions.Keys)
            _attachedDefinitions.Add(key, regions[key]);
    }

    /// <summary>
    /// Applies supported typed style values while preserving explicit standard settings.
    /// </summary>
    public void Apply(UIRegistry registry)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(registry);
        Clear(registry);
        ApplyStyles(registry);
    }

    internal static void Clear(UIRegistry registry)
    {
        foreach (var previous in registry.SkinStyles)
            if (registry.Styles.TryGet(previous.Key, out Style? current))
            {
                Style? restored = previous.Value.Restore(current!);
                if (restored is null)
                    registry.Styles.RemoveSkinStyle(previous.Key);
                else
                    registry.Styles.Set(previous.Key, restored);
            }

        registry.SkinStyles.Clear();
        registry.SkinBrushes.Clear();
        registry.SkinBrushReferences.Clear();
        registry.Skin = null;
        registry.TextureRegions.SetFallback(null);
        registry.Brushes.SetFallback(null);
    }

    private void ApplyStyles(UIRegistry registry)
    {
        foreach (var item in _styles)
        {
            var style = new Style
            {
                BasedOn = item.Base
            };
            if (registry.Styles.TryGet(item.Key, out Style? existing))
                foreach (var value in existing!.Values)
                    style[value.Key] = value.Value;
            foreach (var value in item.Values)
                ApplyValue(style, value.Key, value.Value);
            registry.SkinStyles[item.Key] = new SkinStyleState(existing, style);
            registry.Styles.Set(item.Key, style);
        }

        registry.Skin = this;
        registry.TextureRegions.SetFallback(TextureRegions);
        registry.Brushes.SetFallback(Brushes);

        CaptureBrushBaselines(registry);
    }

    /// <summary>Captures the original skin brush values before application styles can be edited.</summary>
    /// <param name="registry">The registry receiving the applied skin.</param>
    private static void CaptureBrushBaselines(UIRegistry registry)
    {
        string[] properties =
        {
            nameof(Control.Background),
            nameof(Control.HoverBackground),
            nameof(Control.PressedBackground),
            nameof(Control.DisabledBackground),
            nameof(Control.FocusedBorder),
            nameof(Control.Border)
        };

        foreach (string style in registry.Styles.Keys)
        {
            var values = new Dictionary<string, Brush?>(StringComparer.Ordinal);
            Dictionary<string, (string Reference, string? Name)>? references = null;

            foreach (string property in properties)
            {
                if (!registry.Styles.TryResolve(style, property, out object? value))
                {
                    values[property] = Color.Transparent.ToBrush();
                    continue;
                }

                if (value is string text)
                {
                    string? name = ResourceReference.TryParse(text, out string kind, out string key) && kind == "Brush" ? key : null;
                    references ??= new(StringComparer.Ordinal);
                    references.Add(property, (text, name));
                    values[property] = ResolveBrushBaseline(registry, text, name);
                }
                else
                    values[property] = registry.Converters.Convert<Brush>("Brush", value!);
            }

            registry.SkinBrushes[style] = values;
            if (references is not null)
                registry.SkinBrushReferences[style] = references;
        }
    }

    /// <summary>Refreshes original textual brush baselines without capturing subsequent style overrides.</summary>
    /// <param name="registry">The registry whose effective brush names may have changed.</param>
    /// <param name="convertersChanged">Whether literal values also need to be parsed again.</param>
    internal static void RefreshBrushBaselines(UIRegistry registry, bool convertersChanged)
    {
        foreach (var style in registry.SkinBrushReferences)
        {
            var values = registry.SkinBrushes[style.Key];
            foreach (var entry in style.Value)
                if (convertersChanged || entry.Value.Name is not null)
                    values[entry.Key] = ResolveBrushBaseline(registry, entry.Value.Reference, entry.Value.Name);
        }
    }

    /// <summary>Resolves the baseline through the same converter as the effective style property.</summary>
    /// <param name="registry">The active UI registry.</param>
    /// <param name="reference">The original authored brush reference.</param>
    /// <param name="name">The referenced brush name, or null for a literal.</param>
    /// <returns>The current brush, or null if the historical reference is no longer available.</returns>
    private static Brush? ResolveBrushBaseline(UIRegistry registry, string reference, string? name) =>
        name is null || registry.Brushes.TryGet(name, out _) ? registry.Converters.Convert<Brush>("Brush", reference) : null;

    /// <summary>Collects named brush resources reachable through a control's actual style chains.</summary>
    /// <param name="control">The control owning the style and the standard style.</param>
    /// <param name="registry">The active UI registry.</param>
    /// <param name="brushes">The reference-identity set receiving available brush instances.</param>
    /// <returns>Whether any effective skin part references a brush, even if its registration is currently absent.</returns>
    internal bool CollectPartBrushes(Control control, UIRegistry registry, HashSet<Brush> brushes)
    {
        if (!_hasBrushParts)
            return false;

        bool found = CollectPartBrushes(control.StyleId, control, null, registry, brushes);
        if (control.StandardStyleName != control.StyleId)
            found |= CollectPartBrushes(control.StandardStyleName, control, null, registry, brushes);

        return found;
    }

    /// <summary>Collects named brush resources from a shared style part used explicitly by a control.</summary>
    /// <param name="style">The explicit style identifier.</param>
    /// <param name="part">The requested part, or null for all parts of the style.</param>
    /// <param name="registry">The active UI registry.</param>
    /// <param name="brushes">The reference-identity set receiving available brush instances.</param>
    /// <returns>Whether any effective matching part references a brush.</returns>
    internal bool CollectStylePartBrushes(string style, string? part, UIRegistry registry, HashSet<Brush> brushes) =>
        _hasBrushParts && CollectPartBrushes(style, null, part, registry, brushes);

    /// <summary>Collects the effective brush references for the states declared along one style chain.</summary>
    /// <param name="initial">The initial style identifier.</param>
    /// <param name="control">The control for combined style resolution, or null for an explicit style.</param>
    /// <param name="partFilter">The optional explicit part name.</param>
    /// <param name="registry">The active UI registry.</param>
    /// <param name="brushes">The destination set.</param>
    /// <returns>Whether a matching brush reference was found.</returns>
    private bool CollectPartBrushes(string? initial, Control? control, string? partFilter, UIRegistry registry, HashSet<Brush> brushes)
    {
        if (string.IsNullOrEmpty(initial))
            return false;

        var styles = registry.Styles;
        string? key = initial;
        int depth = 0;
        bool found = false;
        while (key is not null && styles.TryGet(key, out Style? style))
        {
            if (++depth > styles.Count)
                throw new InvalidOperationException("Cyclic style inheritance.");

            if (_parts.TryGetValue(key, out var parts))
                foreach (var part in parts)
                {
                    if ((partFilter is not null && part.Key != partFilter) ||
                        (control is not null && !control.UsesControlSkinPart(part.Key)))
                        continue;

                    foreach (var state in part.Value)
                    {
                        if (!state.Value.IsBrush)
                            continue;

                        (string Key, bool IsBrush) resource;
                        bool resolved = control is not null
                            ? FindResource(control, part.Key, state.Key, styles, out resource)
                            : FindStyleResource(initial, part.Key, state.Key, styles, out resource);

                        if (!resolved || !resource.IsBrush)
                            continue;

                        found = true;
                        if (registry.Brushes.TryGet(resource.Key, out Brush? brush))
                            brushes.Add(brush);
                    }
                }

            key = style!.BasedOn;
        }

        return found;
    }

    private readonly Dictionary<(string Id, string? Kind, string Part, string State), (string Key, bool IsBrush)?> _resolution = new();
    private int _resolutionRevision = -1;
    private StyleRegistry? _resolutionStyles;
    internal bool Find(Control control, string part, string state, StyleRegistry styles, out SkinRegion? region)
    {
        bool found = FindResource(control, part, state, styles, out var resource) && !resource.IsBrush;
        region = found ? _regions[resource.Key] : null;
        return found;
    }

    /// <summary>Resolves a skin part to its registered brush or region, retaining style and state fallback.</summary>
    /// <param name="control">The control whose styles are searched.</param>
    /// <param name="part">The visual part name.</param>
    /// <param name="state">The requested visual state.</param>
    /// <param name="styles">The active style registry.</param>
    /// <param name="resource">The resolved resource key and whether it is a brush.</param>
    /// <returns>Whether a resource was found.</returns>
    internal bool FindResource(Control control, string part, string state, StyleRegistry styles, out (string Key, bool IsBrush) resource)
    {
        if (!ReferenceEquals(_resolutionStyles, styles) || _resolutionRevision != styles.Revision)
        {
            _resolution.Clear();
            _resolutionRevision = styles.Revision;
            _resolutionStyles = styles;
        }

        var key = (control.StyleId, control.StandardStyleName, part, state);
        if (_resolution.TryGetValue(key, out var cached))
        {
            resource = cached.GetValueOrDefault();
            return cached.HasValue;
        }

        bool found = FindUncached(control, part, state, styles, out resource);
        _resolution[key] = found ? resource : null;
        return found;
    }

    /// <summary>Searches state fallbacks and style inheritance for a skin resource.</summary>
    /// <param name="control">The control whose styles are searched.</param>
    /// <param name="part">The visual part name.</param>
    /// <param name="state">The requested state.</param>
    /// <param name="styles">The active style registry.</param>
    /// <param name="resource">The resolved brush or region key.</param>
    /// <returns>Whether a resource was found.</returns>
    private bool FindUncached(Control control, string part, string state, StyleRegistry styles, out (string Key, bool IsBrush) resource)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var candidates = new List<string>
        {
            state
        };
        int dot = state.IndexOf('.');
        if (dot >= 0)
        {
            candidates.Add(state[..dot] + ".Normal");
            candidates.Add(state[(dot + 1)..]);
        }

        if (!candidates.Contains("Normal"))
            candidates.Add("Normal");
        foreach (string candidate in candidates)
            foreach (string? initial in new[]
            {
                control.StyleId,
                control.StandardStyleName
            }

            )
            {
                string? key = string.IsNullOrEmpty(initial) ? null : initial;
                int depth = 0;
                while (key is not null)
                {
                    if (++depth > styles.Count + 1)
                        throw new InvalidOperationException("Cyclic style chain.");
                    if (_parts.TryGetValue(key, out var parts) && parts.TryGetValue(part, out var states) && states.TryGetValue(candidate, out var name))
                    {
                        resource = name;
                        return true;
                    }

                    key = styles[key].BasedOn;
                }
            }

        resource = default;
        return false;
    }

    /// <summary>
    /// Resolves legacy native skin keys to the corresponding control style property names.
    /// Other keys remain unchanged so registered and application-specific controls can handle them.
    /// </summary>
    /// <param name="key">The original native style property key.</param>
    /// <returns>The canonical style property key.</returns>
    public static string NormalizeStylePropertyName(string key) => key switch
    {
        "ContentPadding" => nameof(Control.Padding),
        "Thickness" => nameof(ScrollBar.ScrollBarThickness),
        "TileSpacing" => "Spacing",
        _ => key
    };

    /// <summary>Preserves authored style values and resolves supported native resource references.</summary>
    /// <param name="style">The destination style.</param>
    /// <param name="key">The authored property name.</param>
    /// <param name="text">The authored property value.</param>
    private void ApplyValue(Style style, string key, string text)
    {
        string mapped = NormalizeStylePropertyName(key);

        if (ResourceReference.TryParse(text, out string kind, out string name))
        {
            switch (kind)
            {
                case "Color":
                    if (!_palette.TryGetValue(name, out Color color))
                        throw new InvalidDataException($"Unknown palette color '{name}'.");

                    text = $"{color.R},{color.G},{color.B},{color.A}";
                    break;

                case "TextureRegion" when mapped == nameof(Image.Region):
                    if (!_regions.ContainsKey(name))
                        throw new InvalidDataException($"Unknown skin region '{name}'.");

                    text = name;
                    break;

                case "Font" when mapped == nameof(Control.FontName):
                case "Style" when mapped == nameof(Window.CloseButtonStyle):
                    text = name;
                    break;

                default:
                    // Explicit control converters own application-specific values. Preserve the reference
                    // verbatim instead of rejecting an otherwise unknown or unused style property.
                    break;
            }
        }
        else if (_palette.TryGetValue(text, out Color color))
            text = $"{color.R},{color.G},{color.B},{color.A}";

        style[mapped] = text;
    }

    internal bool FindStyle(string initial, string part, string state, StyleRegistry styles, out SkinRegion? region)
    {
        bool found = FindStyleResource(initial, part, state, styles, out var resource) && !resource.IsBrush;
        region = found ? _regions[resource.Key] : null;
        return found;
    }

    /// <summary>Resolves a named style part to its registered brush or region.</summary>
    /// <param name="initial">The initial style ID.</param>
    /// <param name="part">The visual part name.</param>
    /// <param name="state">The requested visual state.</param>
    /// <param name="styles">The active style registry.</param>
    /// <param name="resource">The resolved resource key and whether it is a brush.</param>
    /// <returns>Whether a resource was found.</returns>
    internal bool FindStyleResource(string initial, string part, string state, StyleRegistry styles, out (string Key, bool IsBrush) resource)
    {
        for (int candidateIndex = 0; candidateIndex < 2; candidateIndex++)
        {
            string candidate = candidateIndex == 0 ? state : "Normal";
            string? key = initial;
            int depth = 0;
            while (key is not null)
            {
                if (++depth > styles.Count + 1)
                    throw new InvalidOperationException("Cyclic style chain.");
                if (_parts.TryGetValue(key, out var parts) && parts.TryGetValue(part, out var states) && states.TryGetValue(candidate, out var name))
                {
                    resource = name;
                    return true;
                }

                key = styles[key].BasedOn;
            }
        }

        resource = default;
        return false;
    }

    private static string Required(XElement node, string key) => (string? )node.Attribute(key) ?? throw new InvalidDataException($"Missing XML attribute '{key}'.");
    private static int Int(XElement node, string key) => int.Parse(Required(node, key), CultureInfo.InvariantCulture);
    internal static Color ParseColor(string text)
    {
        text = text.TrimStart('#');
        if (text.Length is not (6 or 8))
            throw new FormatException("Use RRGGBB or RRGGBBAA.");
        byte R(int i) => byte.Parse(text.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return Color.FromNonPremultiplied(R(0), R(2), R(4), text.Length == 8 ? R(6) : 255);
    }

    /// <summary>
    /// Disposes an owned atlas texture.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        if (_ownsTexture)
        {
            foreach (Texture2D texture in new HashSet<Texture2D>(_textures.Values))
                texture.Dispose();
        }

        _textures.Clear();
        _attachedDefinitions.Clear();
        TextureRegions.Clear();
        Brushes.Clear();
        Texture = null;
        _disposed = true;
    }
}

# Controls skins

Five interchangeable skins are included:

| Folder | Appearance |
| --- | --- |
| `SachssoftDark` | Original dark skin with cyan accents |
| `SachssoftLight` | Light surfaces with blue accents |
| `SachssoftModern` | Rounded charcoal surfaces with violet accents |
| `SachssoftFuturistic` | Angular navy frames with cyan accents |
| `SachssoftMedieval` | Parchment, wood grain and bronze frames |

Each folder contains a PNG atlas, an atlas XML and a skin XML. The four new skins cover the registered control styles, including extended controls. Each atlas has 139 frames at 1024 × 512 pixels, with premultiplied alpha, edge extrusion, no trimming and no rotation. Color-picker ramps retain their mathematical colors.

## Loading

```csharp
using Sachssoft.Engine.Controls.Styling;

// Keep the skin alive while the root uses its texture.
_skin = ControlSkin.Load(GraphicsDevice,
    Path.Combine(AppContext.BaseDirectory, "Skins", "SachssoftLight"));
_workspace.SetSkin(_skin);
```

Copy the complete skin folder beside the executable. `Load` reads the single `*.skin.xml` manifest, then its atlas and PNG filenames. An overload accepts an explicit skin manifest filename when a folder contains multiple manifests. XML loading and style application use explicit code without reflection and work with NativeAOT.

To switch skins, load the next skin, call `SetSkin`, then dispose the previous skin. A switch restores properties contributed by the previous skin before applying the new one. Local control property overrides remain active. Apply the new palette separately to application-specific styles; the gallery demonstrates this with `ApplyPalette`.

## Named texture regions

`UIRegistry.TextureRegions` resolves explicitly registered `ITextureRegion` instances before active skin regions. Register or replace a local region using `Register` or `Set`; `Remove` reveals the skin entry again. Skin switches preserve local entries. The application owns textures used by local registrations.

Existing skin XML is loaded into core texture regions when its atlas is attached. Style parts continue to resolve their named regions and state fallbacks. `ControlDrawContext.DrawSkinRegion` resolves named regions, and `DrawTextureRegion` draws a region directly.

The existing XML modes map to core regions: Fixed uses Uniform stretch, Stretch fills, Tile repeats both axes, and NineSlice/NineSliceRepeat use SingleNinePatch. Small patch destinations crop fixed borders instead of scaling them. The legacy atlas metadata remains available for headless validation and image source lookup.

## Typed region XML and additional atlases

Existing `Region` entries remain valid. New manifests can declare all seven core types directly. The root's `atlas` attribute is the primary atlas, with the reserved key `default`. Additional atlases use unique keys; each atlas XML declares its own PNG via `imagePath`. All files remain in the skin folder.

```xml
<UiSkin name="Example" atlas="main.atlas.xml">
    <Atlases>
        <Atlas key="decor" file="decor.atlas.xml" />
    </Atlases>
    <Regions>
        <TextureRegion key="icon" frame="close" />
        <StretchTextureRegion key="logo" frame="logo" stretchMode="Uniform" />
        <TileTextureRegion key="wood" frame="decor:wood" repeatMode="RepeatXY" />
        <SingleThreePatchTextureRegion key="bar" frame="bar"
            orientation="Horizontal" start="8" end="8" repeatMode="RepeatX" />
        <MultiThreePatchTextureRegion key="rail" orientation="Vertical"
            start="cap_top" center="decor:rail" end="cap_bottom" repeatMode="RepeatY" />
        <SingleNinePatchTextureRegion key="button" frame="button"
            insets="12,12,12,12" repeatMode="None" />
        <MultiNinePatchTextureRegion key="window"
            topLeft="tl" top="decor:top" topRight="tr"
            left="left" right="right"
            bottomLeft="bl" bottom="decor:bottom" bottomRight="br"
            repeatMode="RepeatXY" />
    </Regions>
    <Styles>
        <Style key="Button">
            <Part name="Background">
                <State name="Normal" region="{TextureRegion button}" />
            </Part>
        </Style>
    </Styles>
</UiSkin>
```

Omit a MultiPatch attribute or child element for an empty patch. Nonempty fixed borders must have matching widths or heights. Unqualified frame references resolve in the primary atlas; qualified references use `atlasKey:frame`. Stretch defaults to Fill, Tile repeats both axes by default, and patch regions default to no repetition. ThreePatch requires an orientation.

Named frames are optional. A direct source uses a declared texture key and `sourceBounds` in x,y,width,height order:

```xml
<TextureRegion key="icon" texture="default" sourceBounds="32,64,128,128" />

<MultiThreePatchTextureRegion key="rail" orientation="Vertical"
    start="cap_top" end="cap_bottom" repeatMode="RepeatY">
    <center texture="decor" sourceBounds="32,64,16,32" />
</MultiThreePatchTextureRegion>
```

All single region types accept either source syntax. MultiPatch regions allow named frame attributes and direct child sources to be mixed. A patch child may also use a `frame` attribute. Duplicate patch definitions, mixed frame and direct source attributes, unknown texture keys, and out-of-bounds rectangles are rejected during headless loading. The writer prefers a matching named frame when available and otherwise writes direct source bounds.

`ControlSkin.Load` loads and owns all declared textures. For headless validation use `ControlSkin.Read(skinStream, openAtlas)`, where the resolver opens each declared XML filename. The single-atlas stream overload remains available. Attach borrowed textures with `AttachTextures` using atlas keys, including `default`, and write the validated manifest with `ControlSkin.Write(stream)`. The manifest preserves its declared palette, styles and atlases. With attached textures, the writer also serializes current built-in regions from the skin's own registry, including changes to their modes and newly registered entries using declared atlas textures. Unchanged definitions retain their original syntax. Unknown region types, undeclared textures, invalid source bounds and missing style references are rejected. Application overrides in UIRegistry remain separate. Atlas XML and PNG files are external resources, not embedded in the saved manifest.

## Typed resource references

Use `{Kind Name}` to distinguish registered resources from literal values. The supported skin contexts are:

- `{Color name}` in palette-valued style properties and brush color/tint attributes.
- `{TextureRegion name}` in state region attributes, TextureBrush region attributes, and Image Region style values.
- `{Brush name}` in Brush-valued style properties and state brush attributes.
- `{Font name}` in FontName style values; the existing font lookup resolves the family.
- `{Style name}` in basedOn and CloseButtonStyle.

A state may alternatively use `value="{TextureRegion name}"` or `value="{Brush name}"`. Specify only one resource attribute. Existing unbraced resource names remain accepted. Visual Control properties use Brush values. Color palette references remain supported for solid colors.

```xml
<Value property="Foreground" value="{Color text}" />
<State name="Normal" region="{TextureRegion button_normal}" />
<State name="Hover" brush="{Brush Button.Fill}" />
```

## Named brushes

`UIRegistry.Brushes` resolves explicitly registered brushes before the active skin's named brushes. Use `Register`, `Set`, `TryGet`, `Remove` and `Clear` as with texture regions. Registries borrow brushes and their graphics resources.

```xml
<Brushes>
    <SolidColorBrush key="Panel.Fill" color="#273044" opacity="0.9" />
    <TextureBrush key="Button.Fill" region="{TextureRegion button}" opacity="1" />
    <TextureBrush key="Decor.Fill" tint="#FFFFFF" alphaMode="Premultiplied">
        <TileTextureRegion texture="decor" sourceBounds="32,64,16,32" />
    </TextureBrush>
</Brushes>
```

A texture brush references a named region or includes one inline region of any supported type. Colors and tints accept palette names, straight hexadecimal RGBA, or comma-separated premultiplied RGBA bytes. Opacity defaults to 1; texture tint defaults to white and alphaMode to Premultiplied. Solid brushes are available during headless loading, texture brushes are instantiated when atlas textures are attached. Attaching textures rebuilds the skin registries from their manifest definitions.

`ControlSkin.Write` saves current skin brushes, using named region references when possible and inline regions otherwise. Pending texture brush definitions survive headless writing. Application registry overrides are not serialized. Custom brush types have no built-in XML representation.

### Brush ownership and editing

Color literals create independent solid brushes. Explicit typed brush assignments and named registry references borrow the instance, allowing shared visual changes to invalidate attached consumers. Registry names take precedence over skin names. A solid brush default obtained from control metadata is an independent editable copy. The native Inspector accepts Brush properties, previews texture and custom brushes without color conversion, and replaces solid brushes on color edits while preserving their opacity. Use the existing choice editor for explicit named-resource selection.

When attaching replacement atlas textures, solid and custom brush identities are retained along with their edits. Serializable texture brushes are recreated against the replacement atlases with their original tint, alpha mode and opacity. Texture resources that do not belong to the skin cannot be rebound automatically.

Texture brushes fill rectangular destinations and rotated line segments. Rounded capsule fallbacks draw horizontal bands, and procedural shadows draw layered rectangular fills. These do not provide continuous texture masking. Text glyphs still require a solid brush. Atlas glyph tinting supports solid colors, while the native arrow geometry supports non-solid brushes without a masking shader.

### Brush-based style states

```xml
<Style key="Button">
    <Part name="Background">
        <State name="Normal" brush="{Brush Button.Fill}" />
        <State name="Hover" region="{TextureRegion button_hover}" />
    </Part>
</Style>
```

A state references exactly one `brush` or `region`. Brushes share the existing style/state inheritance, local color override and rendering paths. Unknown resources are rejected when loading; removed resources still referenced by styles are rejected when saving. `ControlDrawContext.DrawSkinBrush` draws a named brush directly; optional additional tint modulation applies to the built-in brush types. Existing region-based states and genuine Color properties retain their behavior.

### Image controls

`Image.Region` resolves named regions through the same UI registry, including local overrides and additional atlases. Explicit typed regions and programmatic regions use their own drawing behavior. Existing legacy skin definitions retain the Image control's original crop and Stretch behavior. A directly assigned Image.Source still takes precedence. Built-in composites derive a natural size from their patches; custom regions without source dimensions require explicit layout sizing.

## Example

`Beginner.09.Controls` accepts `--skin dark|light|modern|futuristic|medieval`. The **Skin** menu on the Controls page switches themes at runtime. All gallery pages use the selected palette.

## Rebuilding assets

Run `python Skins/BuildSkins.py` with Pillow installed. `SkinPrimitives.py` supplies the original procedural shapes and glyphs. The script rebuilds the four additional skins from the current Dark manifest and the default styles in `UIRegistry.cs`. Python and Pillow are build tools only; applications do not need them.

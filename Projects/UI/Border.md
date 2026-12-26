# Border

`Sachssoft.Engine.Controls.Border` is a passive single-content decorator derived from `ContentControl`. It uses the native layout, style, ownership, clipping and rendering pipeline. It introduces no shader and no separate texture renderer.

```csharp
var border = new Border
{
    Background = new Color(46, 37, 32).ToBrush(),
    Border = new Color(163, 112, 67).ToBrush(),
    BorderThickness = 2,
    Padding = new Insets2(12),
    Content = new StackPanel()
};
```

The default content alignment is Stretch in both axes. `BorderThickness` is the thickness of the solid rectangular outline; it is reserved in both measure and arrange in addition to `Padding`. As with other content controls, children are clipped to the content bounds. Add several elements by placing a layout container in `Content`.

## XML skin

In an existing skin with a defined `ContentControl` style, add a `Border` style and a derived variant. Reference an existing atlas frame containing the decorative artwork. The transparent center of a frame allows a separately chosen background to remain visible. For a fully opaque framed surface, use the standard `Background` part instead. Do not assign both an opaque framed background and a duplicate frame.

```xml
<Region key="menu_border" frame="menu_frame" mode="NineSliceRepeat" slice="17,17,17,17" />
```

`NineSliceRepeat` requires the separately approved native repeat extension. If that extension is not installed, the existing `NineSlice` mode remains supported but stretches the edges. This Border patch deliberately does not install or change region rendering modes.

```xml
<Style key="Border" basedOn="ContentControl" />
<Style key="Border.Menu" basedOn="Border">
  <Value property="Background" value="#2E2520" />
  <Value property="BorderThickness" value="0" />
  <Value property="Padding" value="17" />
  <Part name="Frame">
    <State name="Normal" region="menu_border" />
  </Part>
</Style>
```

```csharp
var border = new Border { StyleId = "Border.Menu", Content = scrollViewer };
```

For skin artwork, `Padding` should reserve the logical frame thickness. Use `BorderThickness = 0` to avoid a second solid outline. `ContentHorizontalAlignment` and `ContentVerticalAlignment` are supported by the native style API and XML skin loader. A local `Background` override does not remove a separate `Frame` part. The frame is drawn behind content and the solid outline is drawn through the ordinary control overlay.

The `Border` factory is registered in `UIRegistry`. No new custom properties, reflection-based registration, changes to existing skins, or migration of existing game classes are needed. CornerRadius and independently configurable clipping are not introduced by this patch; the control uses existing rectangular clipping and skin artwork for shaped edges.

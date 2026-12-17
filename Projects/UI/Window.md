# Window: Inhaltsgröße und Schließen-Button

```csharp
var window = new Window
{
    Title = "Einstellungen",
    SizeToContent = SizeToContent.WidthAndHeight,
    CloseButtonPlacement = CloseButtonPlacement.Left,
    ShowCloseButton = true,
    CanClose = true,
    Content = settingsPanel
};
workspace.ShowWindow(window);
```

## SizeToContent

| Modus | Verhalten |
|---|---|
| `Manual` | Bisherige Größenwahl über `Width` und `Height`; Standard. |
| `Width` | Breite aus dem Inhalt, konfigurierte Höhe bleibt erhalten. |
| `Height` | Höhe aus dem Inhalt, konfigurierte Breite bleibt erhalten. |
| `WidthAndHeight` | Beide Dimensionen folgen dem Inhalt. |

Auf automatisch berechneten Achsen werden die eingestellten `Width`-/`Height`-Werte ignoriert, aber gespeichert. Ein Wechsel zurück zu `Manual` aktiviert sie wieder. Titelzeile, Titeltext, Schließen-Bereich, Padding und Mindestgrößen fließen in die Berechnung ein. Die Standard-Mindestgröße bleibt erhalten; bei Bedarf `MinWidth` und `MinHeight` anpassen.

Änderungen am Inhalt aktualisieren ein bereits geöffnetes Fenster. Der Workspace hält Overlays innerhalb seines Viewports. Zu breiter umbruchfähiger Inhalt wird unter dieser Breitenbegrenzung neu gemessen. Beim manuellen Ziehen des Resize-Griffs wechselt das Fenster zu `Manual` und verwendet die aktuell sichtbare Größe als Ausgangspunkt. Dialoge erben diese Funktionen.

## Schließen-Button

- `CloseButtonPlacement.Left` / `.Right`: Darstellung und Hit-Test verwenden dieselbe Titelzeilenseite. Der Titel reserviert entsprechend Platz.
- `ShowCloseButton = false`: Button vollständig ausblenden.
- `CanClose = false`: Button sichtbar lassen, aber deaktiviert zeichnen und Pointer-Eingaben nicht auslösen. In diesem Bereich startet auch kein Fensterziehen.
- Die redundante Property `IsCloseButtonEnabled` wurde entfernt. Bestehende Zuweisungen und Style-Schlüssel auf `CanClose` umstellen. Soll ein Button wie bisher ausgeblendet werden, stattdessen `ShowCloseButton = false` verwenden. Programmatisches `Close()` und die Escape-Behandlung von Dialogen bleiben unabhängig.
- `CloseButtonBounds` liefert den aktuellen Trefferbereich in Workspace-Koordinaten, bei ausgeblendetem Button ein leeres Rechteck.

Alle neuen Einstellungen unterstützen Styles, lokale Overrides und `ResetStyleProperty`. Bestehende Skins besitzen bereits einen Disabled-Zustand für den Schließen-Button; zusätzliche Atlasbilder sind nicht erforderlich. Titelmetriken werden beim Layout ermittelt, nicht bei jedem Draw.

## Appearance

- `ShowTitlebar`, `TitleHorizontalAlignment`, `TitleVerticalAlignment`, `TitlePadding`, `TitlebarBackground`, `TitlebarTextColor` and `TitlebarFontSize` customize the title bar independently of the content.
- `CloseButtonWidth`, `CloseButtonHeight` (null = available title-bar height), `CloseButtonMargin` and `CloseButtonIconSize` configure the same geometry for rendering and hit testing. The default margin remains zero for compatibility.
- `CloseButtonStyle` optionally selects an XML-skin style with `CloseButton` and `CloseGlyph` parts. Missing parts fall back to the window skin.
- `ShowShadow`, `ShadowColor`, `ShadowOpacity`, `ShadowSize` and `ShadowOffset` configure the shadow drawn outside the window. It uses the existing NineSlice shadow or a rectangle-based fallback, without new shaders, effects or render targets. Shadows do not participate in layout or input.
- These settings support typed styles, XML skins, local overrides and style resets. Title-only font sizing requires a resizable registered font and a workspace.

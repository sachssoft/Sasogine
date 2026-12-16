# TabControl: Platzierung

```csharp
var tabs = new TabControl
{
    TabStripPlacement = TabStripPlacement.Left,
    HeaderWidth = 160,
    HeaderHeight = 38
};
```

`TabStripPlacement` unterstützt `Top` (Standard), `Left`, `Bottom` und `Right`.
Oben und unten liegen die Tabs nebeneinander, links und rechts untereinander. Die Beschriftungen bleiben horizontal lesbar.

- `HeaderHeight` bestimmt die Höhe jedes Tabs. `HeaderWidth` bestimmt die Breite einer seitlichen Leiste. Eine notwendige Scrollbar kommt mit `ScrollBarThickness` hinzu.
- Überlange Leisten scrollen auf der jeweiligen Achse. Der ausgewählte Tab wird in den sichtbaren Bereich gescrollt.
- Pfeiltasten wechseln im fokussierten Headerbereich links/rechts beziehungsweise oben/unten. `Home`, `End` und `Ctrl+Tab` bleiben verfügbar.
- Platzierung und Breite sind Stylewerte mit lokalen Overrides und `INotifyPropertyChanged`. Auch `style["TabStripPlacement"] = "Right"` ist möglich; die Konvertierung benötigt keine Reflection.
- Ein Wechsel zur Laufzeit behält die Auswahl und vorhandenen Headerinstanzen bei. Der Layoutcache wird nur bei Änderungen erneuert.

Automatisch erzeugte einzeilige Tab-Beschriftungen werden anhand einer gemeinsamen Schriftzeilenhöhe zentriert. Die Tab-Leiste besitzt einen logischen Pixel Innenabstand. Standardmäßig sind der äußere TabControl-Rahmen und der Hintergrundrahmen des internen ScrollViewers deaktiviert; die einzelnen Tab-Buttons behalten ihre Skin-Rahmen. Benutzerdefinierte Header behalten ihr eigenes Textlayout.

Der ausgewählte `TabItem` zeichnet ausschließlich seinen eigenen Inhaltsbereich über den Skin-Part `Content`. Die fünf Standard-Skins verwenden dafür den vorhandenen NineSlice-Bereich `panel`. Ohne Skin stehen eine Hintergrundfarbe und ein einfacher Rahmen zur Verfügung. Der Skin-Rahmen ersetzt die zusätzliche solide Umrandung. Die Tab-Leiste, der äußere TabControl und reine Layout-Container bleiben rahmenlos.

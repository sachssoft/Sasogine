# Sasogine -- Programmier- und Architekturrichtlinie

Diese Richtlinie beschreibt das grundlegende Architekturprinzip für die
Trennung zwischen `Definition` und Engine-Objekt in Sasogine.

Das Prinzip ist mit Architekturmustern wie MVVM vergleichbar: Daten und
deren Verwendung werden bewusst voneinander getrennt. Sasogine verwendet
jedoch ein eigenes Definition-/Engine-Modell.

------------------------------------------------------------------------

## 1. Grundprinzip

Konfigurierbare Daten eines Engine-Objekts werden durch eine
`Definition` beschrieben.

Woher diese Daten stammen, ist für die Architektur nicht relevant.

Beispiele:

-   Code
-   JSON
-   XML
-   Editor
-   Package
-   externe Datenquelle

Entscheidend ist die Grenze:

``` text
Any Source
    │
    ▼
Definition
    │
    ▼
Engine-Objekt
```

Jedes Engine-Objekt stellt seine zugehörige `Definition` öffentlich
bereit.

Für die Verwendung von Definition-Daten durch ein Engine-Objekt
existieren genau zwei Arten:

1.  **Live**
2.  **Applied**

**Live ist grundsätzlich zu bevorzugen.**

Applied soll nur verwendet werden, wenn das Engine-Objekt tatsächlich
einen eigenständigen Zustand benötigt, der sich unabhängig von seiner
`Definition` entwickeln kann.

------------------------------------------------------------------------

## 2. Live

Beim Live-Modell ist die `Definition` die direkte und maßgebliche
Datenquelle des Engine-Objekts.

Das Engine-Objekt verwendet die Werte direkt aus seiner `Definition`.

``` csharp
float zoom = camera.Definition.Zoom;
```

Eine Änderung an der Definition ist unmittelbar wirksam:

``` csharp
camera.Definition.Zoom = 2f;
```

Für diesen Wert ist keine zusätzliche Übertragung in einen eigenen
Zustand des Engine-Objekts erforderlich.

``` text
Definition.Zoom
      │
      ▼
Engine-Objekt verwendet
den Wert direkt
```

### Optionale Engine-Property

Da jedes Engine-Objekt bereits öffentlichen Zugriff auf seine
`Definition` besitzt, ist eine zusätzliche Property im Engine-Objekt
nicht erforderlich.

Sie kann jedoch als Komfort-API angeboten werden:

``` csharp
public float Zoom => Definition.Zoom;
```

Damit sind beispielsweise beide Zugriffe möglich:

``` csharp
camera.Definition.Zoom
camera.Zoom
```

Eine solche Property sollte bevorzugt get-only sein.

Eine schreibbare Proxy-Property ist technisch möglich:

``` csharp
public float Zoom
{
    get => Definition.Zoom;
    set => Definition.Zoom = value;
}
```

Sie ist aus Architektur-Sicht jedoch nicht empfohlen.

Änderungen sollen bevorzugt direkt an der `Definition` vorgenommen
werden:

``` csharp
camera.Definition.Zoom = 2f;
```

Dadurch bleibt eindeutig erkennbar, dass die `Definition` die
eigentliche Datenquelle ist.

### Verwendung

Live soll verwendet werden, wenn die `Definition` selbst den aktuellen
Zustand darstellen kann.

Typische Beispiele:

-   visuelle Eigenschaften,
-   Farben,
-   Kameraeinstellungen,
-   Tool-Einstellungen,
-   Größen,
-   Parameter,
-   unmittelbar editierbare Konfigurationen.

### Live-Regel

> Die `Definition` ist die aktuelle Datenquelle des Engine-Objekts.
>
> Eine zusätzliche get-only Property im Engine-Objekt ist optional.
>
> Live ist gegenüber Applied zu bevorzugen, solange kein unabhängiger
> Zustand des Engine-Objekts erforderlich ist.

------------------------------------------------------------------------

## 3. Applied

Applied wird verwendet, wenn ein Definition-Wert lediglich einen
Ausgangs- oder Konfigurationszustand beschreibt und das Engine-Objekt
anschließend einen davon unabhängigen Zustand besitzt.

Die Übertragung erfolgt innerhalb von:

``` csharp
ConfigureFromDefinition()
```

Beispiel:

``` csharp
protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _body.SetTransform(
        Definition.StartPosition,
        Definition.StartRotation);
}
```

Der Datenfluss ist:

``` text
Definition
    │
    │ ConfigureFromDefinition()
    ▼
Engine-Objekt-Zustand
```

Danach sind beide Zustände bewusst voneinander getrennt:

``` text
Definition State        Engine-Objekt-Zustand
       │                         │
       └────── getrennt ─────────┘
```

Das Engine-Objekt arbeitet anschließend mit seinem eigenen Zustand.

Die `Definition` darf für diesen Wert nicht gleichzeitig als aktueller
Zustand des Engine-Objekts interpretiert werden.

### Applied-Regel

> Applied wird verwendet, wenn das Engine-Objekt einen eigenständigen
> Zustand benötigt.
>
> Die Übertragung aus der `Definition` erfolgt über
> `ConfigureFromDefinition()`.
>
> Danach arbeitet das Engine-Objekt mit seinem eigenen Zustand, bis eine
> erneute Konfiguration erfolgt.

------------------------------------------------------------------------

## 4. Beispiel: Charakter mit Physik

Ein Charakter kann beispielsweise eine Startposition besitzen:

``` csharp
Definition.StartPosition
```

Diese beschreibt ausschließlich die Position, an der der Charakter
beginnen soll.

Beim Konfigurieren des Engine-Objekts wird die Startposition auf einen
Physik-Body angewendet:

``` csharp
protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _body.SetTransform(
        Definition.StartPosition,
        Definition.StartRotation);
}
```

Danach übernimmt beispielsweise Box2D die Bewegung:

``` text
CharacterDefinition.StartPosition
              │
              │ ConfigureFromDefinition()
              ▼
          Box2D Body
              │
              ▼
       Physiksimulation
```

Die aktuelle Position gehört nun zum Zustand des Engine-Objekts
beziehungsweise seines Physik-Bodys.

`Definition.StartPosition` bleibt dagegen die konfigurierte
Startposition.

Deshalb wäre folgende Implementierung falsch:

``` csharp
public Vector2 Position => Definition.StartPosition;
```

Die aktuelle Position muss stattdessen aus dem tatsächlichen Zustand des
Physik-Bodys gelesen werden.

Applied ist in diesem Fall notwendig, weil sich die aktuelle Position
unabhängig von der ursprünglichen Startposition entwickelt.

------------------------------------------------------------------------

## 5. Live gegenüber Applied

Live ist die bevorzugte Architektur.

Applied erzeugt bewusst einen zusätzlichen, von der `Definition`
getrennten Zustand. Deshalb soll Applied nicht verwendet werden, wenn
derselbe Zweck mit Live erreicht werden kann.

### Nicht empfohlen

Wenn `Zoom` keinen unabhängigen Zustand benötigt, wäre folgende
Implementierung unnötig:

``` csharp
private float _zoom;

protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _zoom = Definition.Zoom;
}

public float Zoom => _zoom;
```

Es existieren dadurch unnötig zwei Zustände:

``` text
Definition.Zoom
      │
      ▼
    _zoom
```

### Bevorzugt

Direkter Zugriff:

``` csharp
camera.Definition.Zoom
```

oder optional als get-only Komfort-Property:

``` csharp
public float Zoom => Definition.Zoom;
```

### Entscheidungsregel

``` text
                Definition Property
                        │
                        ▼
       Benötigt das Engine-Objekt einen
        unabhängigen eigenen Zustand?
                  │             │
                Nein            Ja
                  │             │
                  ▼             ▼
                LIVE         APPLIED
                  │             │
          direkt verwenden     │
                                ▼
                    ConfigureFromDefinition()
                                │
                                ▼
                    Engine-Objekt-Zustand
```

Kurz:

> **Live:** Die `Definition` ist die aktuelle Datenquelle.
>
> **Applied:** Die `Definition` konfiguriert einen eigenständigen
> Zustand des Engine-Objekts.

------------------------------------------------------------------------

## 6. ConfigureFromDefinition und Engine-Lifecycle

`ConfigureFromDefinition()` gehört zum allgemeinen Lifecycle eines
Engine-Objekts.

Die Methode kann im Zusammenhang mit folgenden Vorgängen ausgeführt
werden:

-   `Load()`
-   `LoadAsync()`
-   `Reload()`
-   `ReloadAsync()`

``` text
Load / LoadAsync
Reload / ReloadAsync
        │
        ▼
ConfigureFromDefinition()
        │
        ▼
   Engine-Objekt
```

Der Aufruf von `ConfigureFromDefinition()` ist nicht gleichbedeutend
damit, dass alle Eigenschaften Applied verwenden.

### Bei Live

Ein Live-Wert muss innerhalb von `ConfigureFromDefinition()`
normalerweise nicht verarbeitet werden:

``` csharp
public float Zoom => Definition.Zoom;
```

Wird `ConfigureFromDefinition()` durch den Engine-Lifecycle trotzdem
ausgeführt, ist für `Zoom` keine zusätzliche Aktion erforderlich.

### Bei Applied

Applied-Werte werden innerhalb von `ConfigureFromDefinition()` auf den
eigenständigen Zustand des Engine-Objekts angewendet:

``` csharp
protected override void ConfigureFromDefinition()
{
    base.ConfigureFromDefinition();

    _body.SetTransform(
        Definition.StartPosition,
        Definition.StartRotation);
}
```

Ein späteres `Reload()` beziehungsweise `ReloadAsync()` kann dadurch die
aktuellen Werte der `Definition` erneut auf das Engine-Objekt anwenden.

------------------------------------------------------------------------

## 7. Editor und Inspektor

Der Live-/Applied-Unterschied muss nicht als zusätzlicher Modus oder
Metadatum im Engine-Objekt gespeichert werden.

Ein Editor oder Inspektor darf nach einer Änderung an der `Definition`
grundsätzlich ein `Reload()` ausführen.

``` text
Inspektor
    │
    │ Definition ändern
    ▼
Definition
    │
    ▼
Reload()
    │
    ▼
ConfigureFromDefinition()
```

### Live

Die Änderung ist bereits unmittelbar über die `Definition` wirksam.

Der zusätzliche Reload ist für diesen Live-Wert nicht notwendig,
verursacht architektonisch aber kein Problem.

### Applied

Der Reload sorgt dafür, dass der geänderte Definition-Wert über
`ConfigureFromDefinition()` erneut auf den Zustand des Engine-Objekts
angewendet wird.

Dadurch benötigt der Inspektor keine Kenntnis darüber, ob eine einzelne
Property Live oder Applied verwendet wird.

``` text
Inspektor ändert Property
          │
          ▼
        Reload
          │
     ┌────┴────┐
     │         │
    Live    Applied
     │         │
     │         ▼
     │   Wert erneut anwenden
     │
     ▼
keine zusätzliche
Aktion erforderlich
```

------------------------------------------------------------------------

## 8. Vergleich mit MVVM

Das Sasogine-Prinzip ist nicht MVVM, verfolgt aber einen vergleichbaren
architektonischen Gedanken: Daten und deren Verwendung werden klar
voneinander getrennt.

Vereinfacht:

  MVVM        Sasogine
  ----------- -----------------------------------------------------
  Model       `Definition`
  ViewModel   Engine-Objekt
  View        Darstellung / Rendering
  Binding     Verwendung der `Definition` durch das Engine-Objekt

Diese Gegenüberstellung dient nur dem konzeptionellen Verständnis.
Sasogine implementiert kein MVVM.

MVVM beschreibt typischerweise einen Datenfluss wie:

``` text
Model
  │
  ▼
ViewModel
  │
  ▼
View
```

Sasogine konzentriert sich auf:

``` text
Definition
    │
    ▼
Engine-Objekt
```

Dabei existieren genau zwei Arten der Verwendung:

``` text
                    Definition
                        │
              ┌─────────┴─────────┐
              │                   │
              ▼                   ▼
             LIVE               APPLIED
              │                   │
              ▼                   ▼
      direkter Zugriff   ConfigureFromDefinition()
                                  │
                                  ▼
                         Engine-Objekt-Zustand
```

Der wesentliche Unterschied:

**MVVM** beschreibt hauptsächlich die Trennung und Kommunikation
zwischen Model, ViewModel und View.

**Sasogine** definiert die Grenze zwischen `Definition` und
Engine-Objekt und legt fest, wie Definition-Daten vom Engine-Objekt
verwendet werden.

------------------------------------------------------------------------

## 9. Architektur-Kurzregel

Bei einem neuen Definition-basierten Zustand sind nur wenige Fragen
notwendig:

1.  Kann die `Definition` selbst die aktuelle Datenquelle sein?
2.  Falls ja: **Live verwenden.**
3.  Muss sich der Zustand des Engine-Objekts unabhängig von der
    `Definition` entwickeln?
4.  Nur dann: **Applied verwenden und den Zustand über
    `ConfigureFromDefinition()` konfigurieren.**

Das grundlegende Prinzip lautet:

> **Live bevorzugen.**
>
> **Applied nur verwenden, wenn ein eigenständiger Zustand des
> Engine-Objekts tatsächlich erforderlich ist.**
>
> **Bei Applied erfolgt die Übertragung aus der `Definition` über
> `ConfigureFromDefinition()`.**

## Verbindliche Trennung von Definitionen und Serialisierung

Diese Regel gilt für sämtliche Sachssoft-C#-Projekte einschließlich Spiele, Anwendungen, Bibliotheken, Werkzeuge, Beispiele, Tests und Vorlagen, unabhängig von einer Sasogine-Abhängigkeit.

- Definitionen gehören nach `Definitions/`, Persistierungsimplementierungen in einen separaten Ordner `Serialization/` mit entsprechendem Namespace. Die bestehende Architektur von Variety Golf dient als Referenz.
- Definitionen enthalten Properties, Standardwerte, private Property-Speicher und ausschließlich ausdrücklich zulässige Systemmethoden. Die direkte Normalisierung eigener Property-Werte ist erlaubt, beispielsweise mit `Math.Clamp`. Eigene Validierungsmethoden, Hilfsmethoden und Laufzeitlogik sind unabhängig von der Sichtbarkeit verboten. Formatabhängiges Lesen, Schreiben, Laden, Speichern, Migrationen, Datei- und Streamzugriffe sowie Abhängigkeiten von Serialisierungstypen oder formatspezifischen Attributen sind verboten.
- Verstöße gegen die Definition-Architektur sind Fehler. Abweichungen vom Definitions-Ordner oder Namespace und der Member-Reihenfolge sind Warnungen. Den Definition-Analyzer für einen erfolgreichen Build weder entfernen noch umgehen oder abschwächen.
- Serialisierung übernimmt Formatabbildung, Reader, Writer, Persistierung und Kompatibilitätsmigrationen. Abhängigkeiten verlaufen ausschließlich von Serialisierung zu Definitionen. Partial-Klassen, Erweiterungsmethoden oder Weiterleitungen dürfen diese Grenze nicht umgehen.
- Inspector, Laufzeitlogik und Rendering bleiben von der Persistierung getrennt. Bestehende AOT-kompatible Infrastruktur ohne unnötige Abstraktionen wiederverwenden.
- Vor Änderungen Architektur und Aufrufer prüfen. Dateiformate, Standardwerte, Assets, Abwärtskompatibilität und Laufzeitverhalten erhalten. Roundtrip und Laden älterer Dateien testen.
- Verstöße sind blockierende Architekturfehler. Keine neuen Verstöße einführen oder bestehende erweitern. Betroffenen Altcode vor weiteren Funktionen im Subsystem gezielt refaktorieren. Keine ungefragte Umstrukturierung anderer Projekte.

## Verbindliche Technologieauswahl für Sasogine-basierte Projekte

Vor der Implementierung eines Subsystems den aktuellen Sasogine-Quellcode, die öffentliche API, relevante Beispiele und vorhandene Aufrufer prüfen. Variety Golf dient als Referenz für Shader- und Serialisierungsstruktur, nicht als Vorlage für inkompatible Rendering-Pfade. Folgende Zuordnungen sind verbindlich, soweit anwendbar.

| Zuständigkeit | Vorhandene Technologie und Projektstruktur |
| --- | --- |
| Serialisierung | Sasodoc mit `SerializationBase<T>`, `FormatReaderBase` und `FormatWriterBase` unter `Serialization/`. Definitionen bleiben unabhängig. XML-, JSON- oder Binary-Formatter an der Persistierungsgrenze auswählen, nicht in einzelnen Mapping-Klassen. |
| Eigene Shader | `Sachssoft.Engine.Graphics.Rendering.ShaderBase` unter `Graphics/Shaders/`. HLSL-Quellen unter `assets/shaders/`. |
| Rendering | Vorhandene Engine-Rendering-APIs und spielspezifische Renderer unter `Graphics/Rendering/`. Für Controls `ControlDrawContext` und dessen nativen Batch verwenden. |
| Ressourcen | Vorhandene `ResourceSourceBase`, `AssemblyResource` und geeignete Ressourcenloader. Eigentümerschaft und Lebensdauer erhalten. |
| Texturatlanten | `KeyedFrameSet` für benannte Atlasframes und `GetTexture(frame)` für die richtige Atlasseite. `TextureRegionRegistry` für benannte UI-Skin-Regionen, nicht als Ersatz für Gameplay-Atlanten. |
| UI | Native Sasogine Controls und Skin-Infrastruktur. Kein Myra und kein paralleles Control-Framework. |
| Styled Properties | Vorhandene Style-Property-Quellcodegenerierung mit C# Partial Properties und `StylePropertyAttribute` für Editor-Metadaten. Generierte Dateien nicht manuell bearbeiten. |
| Szenen | `IScene` und vorhandener Lebenszyklus von `ISceneManager`. Keine parallele Szenenverwaltung. |

### Shader- und Rendering-Vorgaben

- Effektparameter in typisierten, von `ShaderBase` abgeleiteten Shader-Klassen verwalten. Zustand in Properties speichern, in `Apply()` übertragen, `Clone()` korrekt implementieren und Eigentümerschaft sowie Freigabe des Effekts beachten.
- .fx-Quellen mit kompatiblem MGFXC oder Sasogine Shader Generator kompilieren. Für unterstützte Backends `gl/*_gl.mgfxo`, `dx/*_dx.mgfxo`, `dx12/*_dx12.mgfxo` und `vk/*_vk.mgfxo` verwenden. Zur Laufzeit das passende Backend auswählen. Keine nicht unterstützten Backends erzwingen oder ungeprüfte Validierung behaupten.
- Spielspezifische Effekte bleiben im Spiel. Renderer verantworten Zeichenablauf und Grafikzustand, Shader die Effektparameter und Gameplay den Simulationszustand.
- Tatsächlichen Rendering-Pfad auf Effektunterstützung prüfen. `ShaderBase` allein ermöglicht keine eigenen Effekte in `ControlDrawContext` oder `ControlFrameBatch`. Batching, Clipping, Transformationen, Alpha-Modus und Ressourcenlebensdauer beachten. Kontext-eigene Batches nicht eigenmächtig beginnen oder beenden und Grafikzustand in Custom Controls nicht entgegen deren Vertrag ändern.
- Reicht keine vorhandene unterstützte Integration aus, die konkret fehlende Fähigkeit benennen und vor Sasogine-Änderungen oder einem parallelen Rendering-Pfad ausdrückliche Freigabe einholen.

### Verbindlicher Standard für Textur-Alpha und Filterung

Diese Regel gilt für alle Sachssoft-Projekte, einschließlich Spiele, Editoren, nativer Controls, Icons, Sprites, Tiles und Texturatlanten. Projekte ohne Sasogine müssen den entsprechenden Alpha-Vertrag ihres Renderers einhalten.

- Premultiplied Alpha ist der Standard für gemeinsam genutzte Laufzeittexturen und natives Rendering. Die Alpha-Repräsentation der Textur muss zum Blend-State jedes verwendenden Zeichenpfads passen.
- Normale RGBA-PNG-Dateien als Straight-Alpha-Quellgrafiken behandeln. Vor der Konvertierung prüfen, ob der Loader oder die Content-Pipeline bereits vormultipliziert. Für Straight-Alpha-Texturen, die mit Premultiplied Alpha gerendert werden, die vorhandene Funktion `Sachssoft.Engine.Graphics.Texture2DExtensions.ToPremultiplyAlpha()` oder einen vorhandenen Loader mit gleichwertiger Konvertierung verwenden. Genau einmal während der Asset-Vorbereitung konvertieren, niemals beim Zeichnen. Die temporäre Quelltextur freigeben, wenn die Konvertierung eine unabhängige eigene Textur zurückgibt.
- In nativen Controls `Image.AlphaMode` und `TextureAlphaMode.Premultiplied` für vormultiplizierte Texturen verwenden. `TextureAlphaMode.Straight` nur für absichtlich nicht vormultiplizierte Quellen einsetzen. Außerhalb der Controls die unterstützte Blend-Konfiguration auf die Textur abstimmen, etwa `RenderOptions.Default` für Premultiplied Alpha oder `RenderOptions.SceneStraightAlpha` für ausdrücklich verwendetes Straight Alpha.
- Eine korrekt vorbereitete gemeinsame Textur für Spiel, Kartenrenderer und Editorpalette bevorzugen, statt getrennte Konvertierungen oder inkompatible Zeichenpfade einzuführen. Original-PNGs, Alpha-Werte, beabsichtigte Tint-Farben und Deckkraft erhalten. Bereits verarbeitete Texturen niemals erneut vormultiplizieren.
- Atlas-Frame-Grenzen und ausreichend duplizierte Filterränder bei linearer Filterung erhalten. Alpha-Fehler nicht durch Änderung der Grafik, erzwungenes Nearest-Neighbor-Filtering, zusätzliche Konturen oder eigene Shader kaschieren. Alpha-Fehler von tatsächlichem Atlas-Bleeding oder Grafikfehlern unterscheiden.
- Bei Untersuchung oder Validierung der Transparenz teiltransparente Randpixel sowie den tatsächlich verwendeten Loader und Blend-State prüfen. Vorschau und Spielgrafik vor hellem und dunklem Hintergrund, in Originalgröße und bei nicht ganzzahligem Zoom prüfen, gegebenenfalls auch eingefärbte und teiltransparente Varianten. Nicht durchführbare Prüfungen offen benennen.

### Verbindliche Implementierungsprüfung

- Vor Änderungen passende API, Quellpfad, Referenzimplementierung und Zuständigkeitsgrenze ermitteln.
- Vorhandene AOT-kompatible Infrastruktur wiederverwenden. Keine spekulativen Interfaces, doppelten Serializer, Ressourcenmanager oder Rendering-Frameworks.
- Widerspricht die dokumentierte Zuordnung der tatsächlichen API, Abweichung melden und Dokumentation vor deren Anwendung korrigieren. Keine APIs erfinden.
- Projektspezifische Regeln und Engine-Grenzen erhalten. Betroffenes Verhalten validieren und ungeprüfte Backends oder Builds ausdrücklich melden.

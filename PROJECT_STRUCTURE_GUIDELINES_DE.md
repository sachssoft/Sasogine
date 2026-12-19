# Sasogine — Richtlinien zur Projektstruktur von Spielen

[English](PROJECT_STRUCTURE_GUIDELINES_EN.md) · [Programmierarchitektur](PROGRAMMING_ARCHITECTURE_GUIDELINES_DE.md) · [Coding Style](CODING_STYLE_DE.md)

## 1. Zweck und Geltungsbereich

Diese Richtlinie beschreibt die Organisation von Spielen und Werkzeugen auf Basis von Sasogine. Sie ergänzt die Richtlinien zur Programmierarchitektur und zum Coding Style und beschreibt nicht den bestehenden internen Aufbau der Sasogine-Engine. Die folgenden Beispiele sind mögliche Projektstrukturen, keine verbindlichen Vorlagen oder bestehenden API-Verträge.

**Wähle die kleinste für das Projekt geeignete Struktur.** Keine leeren Subsysteme anlegen, bestehende Dateien verschieben oder etablierte Projekte umgestalten, nur um einem Beispiel zu entsprechen. Projektspezifische Konventionen erhalten. Änderungen an Sasogine, Sasogine Controls oder anderen Repositories benötigen die ausdrückliche Zustimmung des Eigentümers.

## 2. Repository- und Projektmappenstruktur

Ein typisches Spiel-Repository kann folgende Bereiche enthalten:

| Ordner oder Datei | Aufgabe |
| --- | --- |
| `src/` | Gemeinsamer Spielquellcode und Projektdateien. |
| `assets/` | Originale Spielinhalte wie Texturen, Schriften, Sounds, Shader und Leveldaten. |
| `docs/` | Spielkonzepte, technische Dokumentation und Diagramme. |
| `targets/` | Optionale plattformspezifische Start- oder Anwendungsprojekte, wenn tatsächlich erforderlich. |
| `tests/` | Test- und Validierungsprojekte, sofern vorhanden. |
| `tools/` | Projektspezifische Entwicklungs- und Inhaltswerkzeuge, wenn benötigt. |
| `licenses/` | Erforderliche Lizenzhinweise von Drittanbietern. |
| `AGENTS.md`, `README.md`, `CHANGELOG.md` | Entwicklungsregeln, Projektdokumentation und Änderungshistorie. |
| `Changelog/` | Einzelne Markdown-Dateien für geplante und veröffentlichte Versionen. |

Projektmappenordner wie `src`, `lib/Sasogine`, `doc` und `info` können Projekte und Dokumente gruppieren, ohne sie auf dem Datenträger zu verschieben. Ein kleines Spiel mit nur einem Projekt benötigt keine separaten Zielprojekte. Nutze das vorhandene Sasogine-Template und dessen unterstützte Zielkonfiguration als Ausgangspunkt.

Verwende gemäß den Entwicklungsregeln des Spiels entweder direkte Projektverweise zum freigegebenen Sasogine-Checkout oder die freigegebenen NuGet-Abhängigkeiten. Die beiden Modi nicht mischen und Engine- oder Backend-Versionen nicht ohne Zustimmung ändern. Projektmappen- und Projektverweise müssen auf die tatsächlichen Projektdateien zeigen. Ein Verweis ist keine Genehmigung, das referenzierte Repository zu bearbeiten.

## 3. Aufgaben der Quellcodeordner

Verwende aussagekräftige englische Namen. Ordner, Namespaces und Typnamen sollen zur bestehenden Projektstruktur passen. Kategorien werden bevorzugt im Plural benannt, etwa `Definitions` und `Objects`. Jede handgeschriebene C#-Datei darf höchstens einen eigenständigen benannten Typ auf Namespace-Ebene enthalten. Jede eigenständige Klasse, Struktur, jedes Record, Interface, Enum und jeder Delegat erhält eine passend benannte eigene Datei. Verschachtelte Typen innerhalb ihres umschließenden Typs sind erlaubt; künstliche Verschachtelung zur Umgehung der Regel ist verboten. Compiler- und Source-Generator-bedingte Deklarationen sowie generierte Dateien und Drittanbietercode bleiben unverändert. Diese Regel gilt verbindlich für alle C#-Projekte von Sachssoft, unabhängig von der Verwendung Sasogines.

| Ordner unter `src/` | Aufgabe |
| --- | --- |
| `Definitions/` | Maßgebliche konfigurierbare Daten, Standardwerte und Objektdefinitionen. |
| `Objects/` | Laufzeitrepräsentationen definitionsbasierter Objekte, beispielsweise Kulissen, interaktive oder im Editor platzierte Objekte. |
| `World/` | Weltzustand, weltspezifische Spielsysteme, Karten, Terrain und Koordination von Entities. |
| `World/Entities/` | Spieleigene Laufzeit-Entities wie Charaktere, Gegner und Geschosse, sofern das Spiel dieses Modell nutzt. |
| `Components/` | Wiederverwendbare Spielkomponenten mit klar abgegrenzter Verantwortung. |
| `Physics/` | Spieleigene Bewegung, Kollisionserkennung, Kollisionsreaktion und physikalische Berechnungen. |
| `Gameplay/` | Regeln, Ziele, Wertungen, Missionen oder Spielmechaniken, die nicht einem einzelnen Weltobjekt zugeordnet sind. |
| `Scenes/` | Szenenlebenszyklus, Übergänge und Zusammenstellung von Welt und Benutzeroberfläche. |
| `Inspector/` | Eigenschaftsinspektoren und Editoradapter zum Bearbeiten von Definitionen oder Objekten. |
| `Serialization/` | Reader, Writer, Konverter, Formatverträge und Serializer-Registrierungen. |
| `Graphics/` | Spielabhängiges Rendering, Meshes, Materialien und Grafikhilfen unter Verwendung vorhandener Engine-Abstraktionen. |
| `Assets/` | Quellcode zur Asset-Ladung, -Registrierung oder -Verwaltung bei Bedarf, getrennt vom Inhaltsordner im Repository-Hauptverzeichnis. |
| `Data/` | Spieldatenmodelle, Profile und Datensätze, die nicht bereits zu Definitions gehören. |
| `Resources/`, `Storages/` | Ressourcenzugriff oder Persistenzdienste nur bei tatsächlichem Bedarf. |

Erstelle fachliche Unterordner, wenn die Anzahl der Typen dies rechtfertigt, zum Beispiel `Definitions/Terrains`, `Objects/Terrains`, `Inspector/Terrains` und `Serialization/Terrains`. Verwende in diesen Bereichen dieselben Fachbegriffe. Erstelle nicht allein aus Gründen der Symmetrie in jeder Kategorie eine entsprechende Klasse.

Die vorgeschlagenen Ordnernamen sind keine neuen Engine-APIs. Vor der Implementierung müssen die tatsächlichen Abhängigkeiten, Lebenszyklusverträge und Signaturen in der passenden Sasogine-Quellcodeversion geprüft werden.

## 4. Definitionen, Laufzeitobjekte und Editorverantwortung

Befolge die [Richtlinien zur Programmierarchitektur](PROGRAMMING_ARCHITECTURE_GUIDELINES_DE.md):

- **Definition:** beschreibt die konfigurierbaren bzw. erstellten Daten und ist die maßgebliche Datenquelle für Live-Werte.
- **Laufzeitobjekt oder Entity:** verwendet bei Live-Eigenschaften die Definition direkt. Applied und eine explizite Übertragung der Konfiguration nur bei Zustand verwenden, der sich zur Laufzeit unabhängig entwickeln muss.
- **Inspector:** bearbeitet die passende Definition oder eine unterstützte Laufzeiteigenschaft über das etablierte Editor-/UI-Modell. Er darf keine zweite maßgebliche Datenquelle werden.
- **Serialization:** speichert den vorgesehenen Datenvertrag und rekonstruiert ihn über unterstützte Fabriken oder Registrierungen. GPU-Ressourcen, UI-Steuerelemente und flüchtigen Laufzeitzustand nicht versehentlich serialisieren.

Beispiel für die Zuordnung (illustrative Namen, keine vorhandenen Engine-Klassen):

| Definition | Laufzeittyp | Optionaler Inspector | Optionale Serialisierung |
| --- | --- | --- | --- |
| `CharacterDefinition` | `Character` | `CharacterInspector` | `CharacterSerializer` |
| `TerrainDefinition` | `Terrain` | `TerrainInspector` | `TerrainSerializer` |
| `DoorDefinition` | `Door` | `DoorInspector` | `DoorSerializer` |

Laufzeitcode darf nicht von rein editorbezogenen Inspektoren abhängen. Zum Lesen und Schreiben von Daten darf die Serialisierung keine renderbare Szene oder Editoroberfläche benötigen. Stabile gespeicherte Identifikatoren und bestehende Dateiformate erhalten. Für Native AOT sind explizit registrierte Fabriken, typisierte Konverter und unterstützte quellcodegenerierte Serializer je nach Bedarf vorzuziehen. Laufzeit-Codegenerierung und nicht unterstützte Reflection vermeiden. Keine eigenen Persistenz- oder Renderingsubsysteme erfinden, wenn vorhandene Möglichkeiten die Anforderungen erfüllen.

## 5. Entities und Weltobjekte

Das Entity-System von Sasogine steht zur Verfügung, wenn es die Anforderungen eines Spiels erfüllt. Ein Spiel darf stattdessen ein eigenes fachliches Entity-System implementieren, zum Beispiel für einen Sandbox-Platformer. Diese Entscheidung erfordert keinen Ersatz von Szenenverwaltung, Rendering, Eingabe, Kamera, Audio, Assets oder Controls aus Sasogine.

- Verwende den bestehenden Engine-Vertrag, wenn er geeignet ist. Prüfe ihn vor der Entscheidung.
- Spieleigene Konzepte wie Lebenspunkte, Inventar, Gegnerverhalten und Bewegungsregeln gehören in das Spiel-Repository.
- Jedes Laufzeitobjekt hat genau einen maßgeblichen Eigentümer. Parallele Repräsentationen desselben Objekts in `Objects` und `World/Entities` vermeiden.
- Typischerweise enthält `Objects` definitionsbasierte platzierte Objekte und `World/Entities` aktive spieleigene Entities. Die tatsächliche Abgrenzung richtet sich nach Spielmechanik und Lebenszyklus, nicht nach einer starren Taxonomie.
- Regeln für Entstehung, Entfernung, Aktualisierungsreihenfolge, Eigentümerschaft und Freigabe müssen eindeutig sein. Engine-Schnittstellen nicht eigenmächtig für ein einzelnes Spiel ändern.
- Engine-Änderungen benötigen eine separate, konkrete Zustimmung des Eigentümers, eine Auswirkungsanalyse für andere Spiele und die Berücksichtigung der Kompatibilität. Spieleigene Lösungen sind vorzuziehen, wenn sie ausreichend sind und Engine-Funktionalität nicht unnötig duplizieren.

## 6. Assets und Serialisierung

Spielinhalte nach ihrem Zweck organisieren, zum Beispiel `assets/entities/`, `assets/terrain/`, `assets/ui/`, `assets/audio/`, `assets/fonts/` und `assets/shaders/`. Auf konsistente Groß-/Kleinschreibung und plattformunabhängige Pfade achten. Die Verpackung von Ressourcen ist projektspezifisch: externe Dateien, Content-Pipelines und eingebettete Ressourcen sind nicht austauschbar. Projektregeln beachten. Inhalte nicht standardmäßig einbetten und gebündelte Engine-Ressourcen nicht ohne Zustimmung verändern.

Bei externen Assets die relativen Pfade im Build- und Publish-Ausgabeverzeichnis erhalten. Ressourcen relativ zur Anwendung oder zum konfigurierten Inhaltsverzeichnis auflösen, nicht über einen absoluten Entwicklerpfad. Drittanbieterlizenzen und Herkunftsnachweise erhalten. Quell-Assets, generierte Inhalte und Laufzeitspeicherstände unterscheiden. Keine privaten Spielstände, Geheimnisse oder unnötigen Build-Ausgaben committen.

## 7. Beispiele

### A. Kleines Spiel oder Prototyp

```text
Game/
├── assets/
├── src/
│   ├── Scenes/
│   │   └── MainScene.cs
│   ├── GameApp.cs
│   ├── Program.cs
│   └── Game.csproj
├── AGENTS.md
└── README.md
```

Definitions, Objects, Physics oder weitere Ordner erst bei tatsächlichem Bedarf ergänzen.

### B. Sandbox-Platformer mit eigenständigen Entities

```text
Game/
├── assets/
│   ├── entities/
│   ├── terrain/
│   └── ui/
└── src/
    ├── Components/
    ├── Definitions/
    │   ├── Characters/
    │   └── Terrains/
    ├── Inspector/
    ├── Objects/
    ├── Physics/
    ├── Scenes/
    ├── Serialization/
    └── World/
        ├── Entities/
        │   ├── Animals/
        │   ├── Characters/
        │   ├── Enemies/
        │   ├── Items/
        │   ├── NPCs/
        │   └── Projectiles/
        └── Terrain/
```

Entities und Bewegung liegen in der Verantwortung des Spiels. Die Engine stellt weiter ihre unterstützte Infrastruktur zur Verfügung. Inspector ist optional, bis ein Editor benötigt wird.

### C. Definitionsbasiertes Spiel mit umfangreichem Editor (z. B. Golfspiel)

```text
Game/
├── assets/
├── docs/
├── src/
│   ├── Components/
│   ├── Definitions/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   ├── Inspector/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   ├── Objects/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   ├── Physics/
│   ├── Scenes/
│   ├── Serialization/
│   │   ├── Facilities/
│   │   ├── Gadgets/
│   │   └── Terrains/
│   └── World/
│       ├── Balls/
│       └── Challenges/
└── targets/
    └── DesktopGL/
```

Einheitliche Fachbegriffe in Definitions, Objects, Inspector und Serialization verwenden. Die gemeinsame Spiellogik bleibt im Quellcodeprojekt. Plattform-Starter übernehmen nur plattformspezifische Startaufgaben. Diese Ordner sind Beispiele und keine verpflichtenden Ergänzungen für ein bestehendes Spiel.

## 8. Arbeitsablauf für Entwicklungsagenten (einschließlich Codex)

1. Die `AGENTS.md` des Spiels, tatsächliche Projektmappen-/Projektdateien und bestehende Struktur lesen. Diese Richtlinie sowie die relevanten Architektur- und Coding-Style-Regeln berücksichtigen.
2. Vor dem Entwurf neuer Typen und Funktionen vorhandene Möglichkeiten suchen. Die gewählte Engine-Version und Repository-Grenzen beachten.
3. Bei Strukturkonzepten zuerst relevante Ordner, Namespace-Grenzen, Eigentümerschaft und Abhängigkeiten vorschlagen. Erst bei eindeutigem Auftragsumfang implementieren.
4. Bei der Implementierung nur erforderliche Ordner, Dateien und Projektverweise ergänzen. Bestehende Namen, Strukturen und öffentliche bzw. gespeicherte Verträge erhalten. Leere Visual-Studio-Ordner können auf ausdrücklichen Wunsch über Projektmetadaten registriert werden. Git verfolgt keine leeren Verzeichnisse.
5. Native-AOT-Kompatibilität, vollständige englische XML-Dokumentation und projektspezifische Changelog-Regeln einhalten. Gemäß den Build-/Testregeln des Projekts validieren. Nicht ausgeführte Tests niemals als bestanden melden.
6. Geänderte Dateien, Einschränkungen und vorgeschlagene Änderungen an anderen Repositories zusammenfassen. Sasogine oder andere Repositories niemals ohne ausdrückliche Zustimmung zur konkreten Änderung bearbeiten.

Bei neuen Projekten unterstützt diese Richtlinie die Wahl einer geeigneten Struktur. Bei bestehenden Projekten hat die etablierte Architektur Vorrang, sofern der Eigentümer nicht ausdrücklich eine Migration beauftragt.

## Template-Struktur

Alle generierten Templates verwenden `src/`, eine Solution und eine README im Stammverzeichnis. Empty und EmptyScene bleiben ausführbare Einzelprojekte. Desktop, EditorDesktop, CrossPlatform und Mobile verwenden eine gemeinsame Library in `src/` und ausführbare Projekte in `targets/<Platform>/`. Originalressourcen liegen in `assets/`. Gemeinsame Versionsdateien liegen in `src/`. Weitere Quellordner nur bei Bedarf anlegen.

## Verbindliche Trennung von Definitionen und Serialisierung

Diese Regel gilt für sämtliche Sachssoft-C#-Projekte einschließlich Spiele, Anwendungen, Bibliotheken, Werkzeuge, Beispiele, Tests und Vorlagen, unabhängig von einer Sasogine-Abhängigkeit.

- Definitionen gehören nach `Definitions/`, Persistierungsimplementierungen in einen separaten Ordner `Serialization/` mit entsprechendem Namespace. Die bestehende Architektur von Variety Golf dient als Referenz.
- Definitionen enthalten Daten, Standardwerte, fachliche Validierung und Kopierlogik. Formatabhängiges Lesen, Schreiben, Laden, Speichern, Migrationen, Datei- und Streamzugriffe sowie Abhängigkeiten von Serialisierungstypen oder formatspezifischen Attributen sind verboten.
- Serialisierung übernimmt Formatabbildung, Reader, Writer, Persistierung und Kompatibilitätsmigrationen. Abhängigkeiten verlaufen ausschließlich von Serialisierung zu Definitionen. Partial-Klassen, Erweiterungsmethoden oder Weiterleitungen dürfen diese Grenze nicht umgehen.
- Inspector, Laufzeitlogik und Rendering bleiben von der Persistierung getrennt. Bestehende AOT-kompatible Infrastruktur ohne unnötige Abstraktionen wiederverwenden.
- Vor Änderungen Architektur und Aufrufer prüfen. Dateiformate, Standardwerte, Assets, Abwärtskompatibilität und Laufzeitverhalten erhalten. Roundtrip und Laden älterer Dateien testen.
- Verstöße sind blockierende Architekturfehler. Keine neuen Verstöße einführen oder bestehende erweitern. Betroffenen Altcode vor weiteren Funktionen im Subsystem gezielt refaktorieren. Keine ungefragte Umstrukturierung anderer Projekte.

# Tile Drawing Tool

[English](tile_drawing_tool.md)

Die Toolkit-Komponente `TileDrawingTool` ist ein wiederverwendbares Editorwerkzeug für orthogonale Kachelraster. Die Anwendung besitzt Karte, Tile-Assets, Serialisierung, AutoTile-Regeln, Shader und Verlauf selbst.

## Integration

`ITileDrawingHandler` wird für das aktive Dokument implementiert. `TryGetTile` unterscheidet gültige leere Zellen (true, null) von nicht verfügbaren Zellen (false). `CanApplyChange` prüft Anwendungsregeln ohne Schreibzugriff. `TryApplyChanges` übernimmt alle akzeptierten Änderungen atomar oder liefert false, ohne die Karte zu verändern. Tile-Definitionen sind Referenzen auf Anwendungsdaten, keine Laufzeitobjekte.

Das Werkzeug wird mit Handler und Raster erstellt und über `ToolComponentBase.Tools` registriert. Der Ausschnitt setzt einen vorhandenen Handler und eine ausgewählte Tile-Definition voraus:

```csharp
var tool = new TileDrawingTool(handler, new TileDrawingGrid(new Size2(16f)))
{
    LayerIndex = 0,
    Shape = new Sachssoft.Engine.Components.Tools.TileDrawing.Shapes.Rectangle { IsFilled = true }
};
tool.Brush.Tile = selectedDefinition;
tool.Brush.Density = 0.5f;
```

Die Werkzeugtypen liegen in `Sachssoft.Engine.Components.Tools`, geometrische Werttypen in `Sachssoft.Engine`, Formen in `Sachssoft.Engine.Components.Tools.TileDrawing.Shapes` und Füllungen in `Sachssoft.Engine.Components.Tools.TileDrawing.Fills`.

Die Eingabe verwendet `ToolInteractions` und `ApplyInteractions`: Action zeichnet oder bestätigt, Context übernimmt im Zeichenmodus eine Tile-Definition und Cancel bricht ab. Die ursprünglichen Interaktionsflags einschließlich Drücken und Loslassen werden weitergegeben; feste Tastenzuweisungen gehören nicht ins Tool. Kamera und Layer werden vom Editor eingestellt. Vor Dokumentwechsel oder Deaktivierung eine laufende Operation abbrechen. Die Ebene wird zu Beginn des Zeichenvorgangs erfasst.

Das Raster verwendet standardmäßig Ursprung und normierten Pivot null, unterstützt rechteckige Kacheln und negative Zellkoordinaten. Für transformierte Gruppen muss die Anwendung Viewport-/Weltkoordinaten in die passenden Rasterkoordinaten umrechnen; das Raster selbst ist orthogonal.

## Formen und Füllungen

| Form | Verhalten |
|---|---|
| Pencil | Durchgängiges Freihandzeichnen |
| Line | Rasterisierte Linie |
| Rectangle, Circle, Ellipse, Triangle | Gefüllt oder Kontur über `IsFilled` |
| Polygon | Zwischenpunkte über `Vertices` aus der Anwendung, gefüllt oder Kontur |

Circle verwendet die größere Zugachse. Die Bedienoberfläche für Polygonpunkte implementiert die Anwendung. Bei `Fill = null` wird die gewählte Form benutzt.

`ITileDrawingFillHandler` ermöglicht `FloodFill`, `BoundaryFill` und `ReplaceAll`. Tile-Vergleiche müssen stabil, reflexiv und symmetrisch sein. Pro angefragter Ebene wird nur eine endliche Menge gültiger Zellen aufgezählt. Flood- und Boundary-Fill unterstützen optional diagonale Nachbarn. Eine Boundary-Definition null bezeichnet eine leere Begrenzung. Der erste Klick legt den Startpunkt fest; Hover-Vorschauen sind standardmäßig deaktiviert.

`MaximumSearchCells` begrenzt die Füllsuche (standardmäßig 1.000.000), `MaximumCells` den Zeichenaufwand und erzeugte Änderungen (65.536). Zu große Operationen werden vollständig verworfen. Bei großen Welten sind endliche Arbeitsbereiche vorzusehen.

## Pinsel

- `Tile`: ausgewählte Definition; `Pattern`: wiederholtes Muster mit null-Lücken; `RandomTiles`: zufällige Alternativen. Muster haben Vorrang.
- `Density`: Belegungsdichte zwischen 0 und 1. Null belegt nichts, eins alle Kandidaten, 0,5 verteilt ungefähr die Hälfte deterministisch. Keine Transparenz und keine exakte Quote.
- `Size`, `Spacing`, `Scatter`: Pinselgröße, Abstand und zufälliger Versatz in Zelleinheiten.
- `Falloff`: Wert zwischen 0 und 1 für den Abfall der Belegung zum Pinselrand.
- `MirrorHorizontal`, `MirrorVertical`, `MirrorCenter`: gespiegelte Zellen mit derselben Tile-Auswahl.
- `RandomSeed`: optionaler fester Seed; Vorschau und Bestätigung verwenden denselben Operations-Seed.
- `IsErasing` am Tool entfernt Kacheln unabhängig von der aktuellen Auswahl.

Die Füllsuche erfolgt unabhängig von Dichte, Abstand und Muster. Größe, Scatter und Falloff erweitern den Füllbereich nicht. Spiegelung darf reflektierte Kopien hinzufügen. Context übernimmt im Zeichenmodus eine einzelne Definition und setzt Muster/Zufallsauswahl zurück.

## Auswahl, Stempel und Verschieben

`Mode = TileDrawingMode.Select` wählt einen inklusiven Rechteckbereich aus. `CopySelection()` übernimmt die Definitionen in `Stamp`, ohne das Dokument zu ändern. `TileDrawingMode.Stamp` platziert das Muster. Den Rückgabewert von `RotateClockwise()`, `FlipHorizontal()` oder `FlipVertical()` wieder `Stamp` zuweisen. Diese Transformationen ändern Zellpositionen, nicht Ausrichtungsmetadaten der Kacheln. `SkipEmptyStampCells` ist standardmäßig true.

`TileDrawingMode.Move` verschiebt die Auswahl innerhalb ihrer Ebene. Quell- und Zielzellen bilden einen atomaren Änderungssatz; überlappende Verschiebungen sind eingeschlossen. Blockierte Stempel oder Verschiebungen werden vollständig abgelehnt. `ClearSelection()` und `CancelDrawing()` setzen den jeweiligen Zustand zurück.

## Platzierungsregeln und Verlauf

`PlacementRule` erhält eine `TileDrawingPlacementRule` mit `Overwrite`, `EmptyOnly` oder `MatchingOnly` (mit Vergleichsdefinition) aus `TileDrawingPlacementMode`. Die Regel filtert Platzierungen; Entfernen wird durch den Handler geprüft. Beim Verschieben gelten überlappende Quellzellen für die Zielprüfung als frei.

Für Undo/Redo implementiert die Anwendung `ITileDrawingHistoryHandler.TryCreateHistoryAction` und weist ihren bestehenden `HistoryService` an `tool.History` zu. Die Erstellung der Aktion verändert das Dokument noch nicht. Vorher-/Nachher-Werte und abhängige Anwendungsänderungen einschließlich AutoTile müssen erfasst werden. Der HistoryService führt die Aktion einmal aus; keine doppelte Verlaufsaufzeichnung. Ohne History-Anbindung übernimmt der Handler die Änderungen direkt.

`LastCommitSucceeded` meldet das Ergebnis des letzten Bestätigungsversuchs im aktiven Modus.

## Vorschau und Rendering

Während der Vorschau bleibt die Karte unverändert. `Cursor.Changes` ist eine aktuelle schreibgeschützte Liste akzeptierter Änderungen; für dauerhafte Schnappschüsse kopieren. Cursorfarben, Konturen und Fehlerdarstellung sind konfigurierbar. Über `DrawingCursor` wird `cursor.Draw(batch)` mit einem von der Scene bereits korrekt begonnenen `ShapeBatch` aufgerufen. Die Scene stellt Shader, Kamera, Grafikzustand und Batch-Lebensdauer bereit. Das Tool erzeugt weder Shader noch SpriteBatch. Die Anwendung kann anhand derselben Änderungen eine Vorschau der tatsächlichen Kacheln zeichnen.

AutoTile, Ebenen, Projektformat, Asset-Auflösung und Editorbefehle bleiben anwendungsspezifisch.

## Regressionstests

Im Repository-Hauptverzeichnis:

```powershell
dotnet run --project .\Tests\TileDrawingTool\TileDrawingTool.Tests.csproj -c Debug
```

Die eigenständigen Prüfungen decken Geometrie, Pinsel, Füllungen, Eingabe, atomare Änderungen, Platzierungsregeln, Auswahl, Stempel und Verlauf ab, ohne ein Grafikgerät zu erzeugen. Echtes Viewport-Rendering, Geräteeingaben und Performance benötigen separate Integrationstests.

Generische Mengen und Dictionaries vergleichen Coordinate2-Werte �ber IEquatable<Coordinate2> und vermeiden dadurch Boxing beim Gleichheitsvergleich. Komponentengleichheit, Operatoren, Hashes und gespeicherte Koordinaten behalten ihre bisherige Bedeutung. F�r wiederholbare F�llmessungen das Pr�fprogramm in Release mit --performance starten. Es pr�ft Karten von 128 � 128 bis 512 � 512, ohne die Kacheldaten zu ver�ndern.

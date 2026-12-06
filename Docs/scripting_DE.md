# Sasogine Scripting

[English](scripting.md)

## Architektur

Sasogine 0.15.0-alpha bietet optionales, sprachunabhängiges Scripting. Nur bei Bedarf `Projects/Scripting/Sachssoft.Sasogine.Scripting.csproj` (oder nach Veröffentlichung das passende Paket) referenzieren. Der Engine-Kern hängt nicht vom Scripting-Projekt ab. Lua, Sachssoft Script, dynamische CLR-Anbindung, ein Skripteditor und eine Interpreter-Sandbox sind nicht enthalten.

| Ebene | Verantwortung |
| --- | --- |
| Basic | EngineObjects, Komponenten, Custom Properties und Berechtigungen. |
| Scripting | Definitionen, Laufzeitverträge, Host, Service, Komponenten, Serialisierung und Diagnose. |
| Separates Sprachprojekt | Implementiert `ScriptEngine`, `ScriptInstance` und optional `ScriptCompiler`. |
| Anwendung | Registriert Engines, vergibt Rechte, löst Assets auf, stellt Funktionen bereit und steuert den Lebenszyklus. |

Der Namespace lautet `Sachssoft.Engine.Scripting`. Das veraltete World-Entity-Modell wird nicht benötigt. EngineObjects und eigene Objekte können `ICustomPropertyProvider` verwenden oder einen eingeschränkten `IScriptHost` bereitstellen.

## Objekt konfigurieren

Pro Komponentenliste wird höchstens eine Skriptkomponente angelegt, die mehrere Skripte verwalten kann. Skript-IDs sind innerhalb der Komponente eindeutig und unterscheiden Groß-/Kleinschreibung. Mehrere Objekte können dieselbe Definition verwenden, besitzen aber unabhängige Laufzeitinstanzen.

Die folgende Integrationsmethode erhält eine bereits implementierte, vertrauenswürdige Sprach-Engine und ein zur Initialisierung vorbereitetes Objekt. Sie aktiviert Scripting bewusst und registriert eine lesbare Property und eine Anwendungsfunktion. Properties nur einmal hinzufügen; doppelte Namen werden abgelehnt.

```csharp
using Sachssoft.Engine.Components;
using Sachssoft.Engine.Properties;
using Sachssoft.Engine.Scripting;

static ScriptComponent ConfigureScripts(ICustomPropertyProvider owner,
    ComponentCollection components, ScriptEngine engine)
{
    owner.AreCustomPropertiesEnabled = true;
    owner.IsScriptingEnabled = true;
    var types = new CustomPropertyRegistry();
    owner.GetOrCreateCustomProperties().Add(
        new CustomPropertyDefinition("health", types.Get("Integer"), 100,
            scriptAccess: CustomPropertyAccess.Read));

    var functions = new ScriptFunctionRegistry();
    functions.Register("getMaxHealth", arguments =>
    {
        if (arguments.Count != 0)
            throw new ArgumentException("No arguments expected.");

        return 100;
    });

    var engines = new ScriptEngineRegistry();
    engines.Register(engine);
    var component = new ScriptComponent(new ScriptService(engines), new ScriptHost(owner, functions));
    components.Add(component);
    return component;
}
```

Ein Lua-Adapter könnte den folgenden beispielhaften Lua-Inhalt interpretieren. Der Konfigurationsmethode muss eine kompatible Engine übergeben werden.

```csharp
var data = ScriptData.FromText("function Update(dt) end");
var definition = new ScriptDefinition("movement", engine.Id, ScriptSource.FromData(data));
component.Add(definition);
components.LoadAll();
```

`LoadAll()`/`UnloadAll()` zusammen mit dem Objekt aufrufen, oder bei eigener Verwaltung `Load()`/`Unload()` direkt verwenden. Beim Laden wird kein Skript gestartet. Für die Scene-Ausführung `ComponentCollection.UpdateForEach(context)` und bei Bedarf `DrawForEach(context)` nutzen; Updates nicht zusätzlich manuell doppelt ausführen. Geladene Komponenten vor dem Entfernen entladen und bei endgültiger Freigabe disposen.

## Berechtigungen und Lebenszyklus

- `IsScriptingEnabled` am Host erlaubt die Skriptausführung. Wird es deaktiviert, sind auch bereitgestellte Funktionen und Aufräum-Callbacks gesperrt. Der Adapter muss seine Ressourcen trotzdem freigeben.
- `AreCustomPropertiesEnabled`, das Scripting-Flag des Providers, `IsEnabled` der Property und ihre individuellen `ScriptAccess`-Rechte bestimmen den Property-Zugriff. Standard ist `None`; `Read`, `Write` und `ReadWrite` werden bewusst vergeben. Schreibwerte müssen dem registrierten Typ und dessen Validierung entsprechen. Veränderbare Werte werden kopiert.
- Anwendungsfunktionen haben eine eigene Positivliste. Argumente und Rechte in jeder Funktion prüfen. Keine unkontrollierten CLR-Objekte, Reflection-, Datei-, Netzwerk- oder Prozesszugriffe freigeben.
- Komponente und einzelne Skripte sind unabhängig aktivierbar. Deaktivieren erhält fehlerfreien Laufzeitzustand; dieselbe Instanz wiederholt beim Aktivieren weder `Awake` noch `Start`.
- Automatische Scene-Callbacks laufen standardmäßig nur im Game-Modus. `AllowNonGameExecution` und `EnableDrawCallback` sind standardmäßig false. Explizite Aufrufe wie `Update(float)`, `FixedUpdate`, `LateUpdate` und `InvokeEvent` kennen keinen Scene-Modus; die Anwendung muss selbst ihre Editor-/Vorschau-Regeln durchsetzen.
- Diese Rechte sind keine Interpreter-Sandbox. Der Sprachadapter muss sichere Wertübergabe, Ressourcenlimits, Abbruch und Bibliothekszugriff kontrollieren. Unbekannte Skripte nicht allein aufgrund erfolgreicher Deserialisierung ausführen.

Erster erlaubter Aufruf: `Awake` → `OnEnable` → `Start` → angeforderter Callback. Beim erneuten Aktivieren folgt nur `OnEnable` vor dem nächsten Callback. Beim erlaubten Entladen erhalten aktive Instanzen `OnDisable`, dann `OnDestroy` und werden freigegeben. Callback-Namen sind optional und beachten Groß-/Kleinschreibung. Update/FixedUpdate/LateUpdate erhalten Sekunden, Draw erhält View-Index und View-Anzahl, kein Grafikgerät. Eigene Ereignisse über `InvokeEvent(name, arguments)` aufrufen. Fixed-/LateUpdate-Taktung gehört der Anwendung. Keine rekursiven Aufrufe oder Komponentenänderungen aus Callbacks heraus. Alle Operationen auf dem zuständigen Anwendungsthread ausführen.

## Quelltext, Referenzen und Veröffentlichung

`ScriptSource.FromData(ScriptData.FromText(text))` speichert UTF-8-Quelltext direkt in der Asset-Konfiguration. `ScriptSource.FromData(new ScriptData(ScriptDataFormat.Binary, bytes, version))` speichert sprachspezifische Bytes. `ScriptSource.FromReference(reference, format, version)` speichert nur eine anwendungsspezifische Referenz. Für Referenzen `IScriptSourceResolver` implementieren und an den `ScriptService` übergeben; Pfade, Rechte und Größenlimits prüfen. Inline-Daten in der Serialisierung sind keine .NET EmbeddedResources.

Eine Engine meldet unterstützte Formate und Versionen über `SupportsFormat`. Falls ein Compiler vorhanden ist, kann der Export Folgendes verwenden:

```csharp
var compiled = service.Compile(definition);
var published = new ScriptDefinition(definition.Id, definition.EngineId,
    ScriptSource.FromData(compiled));
```

Kompilieren startet keine Laufzeitinstanz und verändert die ursprüngliche Definition nicht. Die Anwendung entscheidet beim Veröffentlichen, ob Klartext, kompatible Binärdaten oder Referenzen mitgeliefert werden. Vertraulichen Quelltext nicht versehentlich packen. Binärdaten sind nicht automatisch portabel, verschlüsselt oder gegen Rückgewinnung geschützt. Keine Geheimnisse in Skripten ablegen. Sasogine liefert keinen Compiler mit.

## Serialisierung

`ScriptComponentDefinition` enthält Reihenfolge, Skript- und Engine-IDs, Speicherformen, Inhalte, Formatversionen und konfigurierte Aktivierungsflags. Schema-Version 1 verwendet explizites JSON mit UTF-8-Text, Base64-Bytes oder einem Referenzfeld. Base64 ist keine Verschlüsselung. Beim Lesen wird kein Skript aufgelöst oder ausgeführt.

```csharp
using (var output = File.Create("scripts.json"))
{
    ScriptComponentSerialization.Write(output, component.CaptureDefinition());
}

using var input = File.OpenRead("scripts.json");
var configuration = ScriptComponentSerialization.Read(input);
component.Unload();
component.ApplyDefinition(configuration);
component.AllowNonGameExecution = false;
```

Vor dem Laden alle Ausführungsrechte und referenzierten Assets prüfen. Das Beispiel deaktiviert die Nicht-Spiel-Ausführung nach Übernahme der Konfiguration. `Load()` später selbst oder über den Objektlebenszyklus aufrufen. Stream und Eingabegrößenlimits gehören der Anwendung. Custom-Property-Persistenz ist separat; `GetSerializableProperties()` und registrierte Property-Typ-IDs verwenden. Laufzeitinstanzen, Fehlerzustände und aktuelle Interpreter-Variablen speichert die Komponentenserialisierung nicht.

## Diagnose

`DiagnosticReported` für Protokolle abonnieren. Die Meldung enthält Definition, Operation, Fehler, Callback und optional Zeile/Spalte des Adapters. Eine fehlerhafte Instanz wird freigegeben und als `IsFaulted` markiert, ohne ihr konfiguriertes `IsEnabled` zu ändern. Andere Skripte laufen weiter. `LastDiagnostic` prüfen und nach Behebung außerhalb von Callbacks `ResetScriptFault(id)` aufrufen; beim nächsten erlaubten Dispatch entsteht frischer Laufzeitzustand. Direkte Service-Aufrufe melden Auflösungs- und Laufzeitfehler als `ScriptException`. Fehler von Diagnose-Abonnenten bleiben in der Diagnose erhalten; Abonnenten dürfen die Komponente während der Benachrichtigung nicht verändern.

## Regressionstests

Die ausführbaren Tests verwenden eine deterministische Test-Engine und einen In-Memory-Resolver, ohne echten Interpreter oder Grafikgerät.

```powershell
dotnet run --project Tests/Scripting/Scripting.Tests.csproj
```

Die Tests decken Property-/Funktionsrechte, Registrierung, unabhängigen Zustand, Kompilierung, verzögerte Aktivierung, Lebenszyklus, Fehlerbehebung und JSON-Roundtrips samt Eingabevalidierung ab. Scene-Modi, echte Sprachintegration sowie Sicherheit und Performance müssen zusätzlich in der Anwendung getestet werden.

Die zeitgesteuerten Update-, FixedUpdate- und LateUpdate-Pfade deaktivieren zuvor aktive Skripte, wenn der Host Scripting sperrt. Dabei werden keine Callback-Argumente angelegt und keine Cleanup-Callbacks ausgef�hrt. Das Pr�fprogramm misst in Release mit --performance einen aufgew�rmten Durchlauf von 1.000 geladenen Komponenten �ber 1.000 Updates bei gesperrtem Host. Gemessen wird der Komponenten-Dispatch unabh�ngig von einem Interpreter.

Derselbe Performance-Befehl misst außerdem 1.000 aktive Komponenten mit jeweils drei unabhängigen Attachments über 100 Updates. Die Test-Engine zeichnet dabei keine Callback-Strings auf. Der aktive zeitbasierte Dispatch erzeugt derzeit pro Komponenten-Update ein Argument-Array und einen geboxten Zeitwert; diese Argumente werden für die Attachments gemeinsam verwendet.

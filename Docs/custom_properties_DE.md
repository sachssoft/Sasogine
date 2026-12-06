# Custom Properties

[English](custom_properties.md)

Custom Properties erweitern EngineObjects und Definitionen optional und sprachunabhängig. Die API liegt im Basic-Projekt und benötigt weder eine Skript-Engine noch einen Editor.

## Konfiguration und Laufzeit

```csharp
using Sachssoft.Engine;
using Sachssoft.Engine.Properties;

var registry = new CustomPropertyRegistry();
var definition = new EngineObjectDefinition
{
    AreCustomPropertiesEnabled = true,
    IsScriptingEnabled = true
};
definition.GetOrCreateCustomProperties().Add(
    new CustomPropertyDefinition("Health", registry.Get("Integer"), 100,
        scriptAccess: CustomPropertyAccess.ReadWrite));
```

Anwendungsobjekte erben wie bisher von `EngineObject<TDefinition>`. Implementiert ihre Definition `ICustomPropertyProvider`, werden Collection und Aktivierungsflags beim Laden vor der abgeleiteten Konfiguration kopiert. Jedes geladene Objekt besitzt unabhängige Laufzeitwerte; beim Reload wird die ursprüngliche Konfiguration erneut angewendet. Anwendungseigene Definitionen können das optionale Interface implementieren. Die vorhandenen Verträge `IEngineObject` und `IEngineObjectDefinition` bleiben unverändert.

`CustomProperties` ist null, solange kein Speicher angelegt wurde. `GetOrCreateCustomProperties()` erzeugt die Collection bei Bedarf, ohne den Zugriff zu aktivieren. Deaktivieren der Flags oder einer Property löscht keine Werte. Vertrauenswürdiger Anwendungscode kann Werte auch bei deaktiviertem Skriptzugriff bearbeiten.

## Skriptzugriff

`TryReadScriptProperty` und `TryWriteScriptProperty` auf einem `ICustomPropertyProvider` verlangen beide `AreCustomPropertiesEnabled`, `IsScriptingEnabled`, das Flag `IsEnabled` der Property und die entsprechende Berechtigung aus `CustomPropertyAccess`. Schreiben prüft zusätzlich den registrierten Datentyp. Standardmäßig sind beide Objektflags und die Skriptberechtigungen deaktiviert. Diese Flags steuern den Zugriff, führen jedoch keine Skripte aus und bilden keine Interpreter-Sandbox. Der Skriptadapter darf nur die kontrollierten Operationen freigeben, nicht die C#-Objekte oder Collections selbst.

## Datentypen und Serialisierung

Die Registry enthält Boolean, Integer, Long, Float, Double, String, Geometrie, Color, Referenzkennungen und häufige primitive Arrays und Listen. Anwendungstypen mit stabilen Kennungen explizit über `CustomPropertyType.Create<T>` registrieren. Enums mit ihrem tatsächlichen Enum-Typ registrieren. Veränderliche Referenztypen benötigen eine unabhängige Kopierfunktion; auch Structs mit veränderlichen Referenzen benötigen eine passende Kopierfunktion. `CreateArray<T>` und `CreateList<T>` kopieren die einzelnen Elemente mit dem übergebenen Elementdeskriptor. Werte sind nicht null; Referenzen werden als von der Anwendung auflösbare Strings gespeichert, nicht als lebende Objektreferenzen.

Das Speicherformat gehört der Anwendung. Über `GetSerializableProperties()` werden die Properties für die Speicherung ermittelt. Name, registrierte Typkennung, Initialwert, aktueller Wert und Zugriffsrechte je nach Dokument- oder Save-Format speichern und über Registry und validierte Property-API wiederherstellen. Aktivierungsflags separat speichern. Deaktivierte Properties bleiben serialisierbar, sofern dies nicht explizit ausgeschaltet wurde. Die API installiert weder einen automatischen Serializer noch eine Inspector-Oberfläche.

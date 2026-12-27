<p align="center">
  <img src="https://raw.githubusercontent.com/sachssoft/Sasogine/main/Assets/Logo/sasogine-logo.png" width="160" alt="Sasogine">
</p>

# Sasogine

[![NuGet](https://img.shields.io/nuget/vpre/Sachssoft.Sasogine?label=NuGet)](https://www.nuget.org/packages/Sachssoft.Sasogine)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512BD4)](https://dotnet.microsoft.com/)
[![MonoGame](https://img.shields.io/badge/MonoGame-3.8.7--preview.1-E73C00)](https://monogame.net/)
[![Native AOT](https://img.shields.io/badge/Native%20AOT-oriented-blue)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![Status](https://img.shields.io/badge/Status-Alpha-orange)](CHANGELOG.md)
[![License](https://img.shields.io/badge/License-View-lightgrey)](LICENSE.md)

**[English](README.md) | [Deutsch](README_DE.md)**

## Übersicht

Sasogine ist ein modular aufgebautes Game-Engine-Framework, das in C# entwickelt wird und auf MonoGame basiert. Es stellt wiederverwendbare Infrastruktur für Spiele, grafische Anwendungen, Editoren und interaktive Werkzeuge bereit.

Der Schwerpunkt liegt auf Performance, expliziter Architektur, Plattformunabhängigkeit, Native-AOT-Kompatibilität und vorhersehbarer Ressourcenverwaltung.

Sasogine erweitert MonoGame um eine eigene Anwendungsarchitektur, Szenenverwaltung, Rendering-Infrastruktur, Ressourcenverwaltung, ein Benutzeroberflächen-Framework und Entwicklungswerkzeuge.

## Entwicklungsstand

| Komponente | Status |
|---|---|
| Paketversion | 0.16.0-alpha |
| Entwicklungsversion | 0.17.0-alpha |
| MonoGame-Abhängigkeit | 3.8.7-preview.1 |
| Zielframeworks | .NET 8, .NET 9, .NET 10 |
| Entwicklungsphase | Alpha |

Sasogine befindet sich in aktiver Entwicklung. APIs, Dateiformate und Plattformintegrationen können sich bis zur stabilen Veröffentlichung ändern.

Veröffentlichte und geplante Änderungen stehen im [Changelog](CHANGELOG.md).

## Hauptfunktionen

- Modulare Anwendungs- und Spielearchitektur
- Szenen- und Komponentenverwaltung
- Erweiterbare Dienste und Plattformabstraktionen
- 2D-Rendering, Geometrie und Shader-Integration
- Texturatlanten und Sprite-Ressourcen
- Ressourcenverwaltung und Paket-Infrastruktur
- Tastatur-, Maus-, Touch- und Gamepad-Eingabe
- Audiowiedergabe und Ressourcenverwaltung
- Eigenes Benutzeroberflächen-Framework
- XML-basierte Definitionen und Gestaltung
- Typisierte Eigenschaften und generierte Metadaten
- Lokalisierungsinfrastruktur
- Roslyn-Analyzer und Source-Generatoren
- Native-AOT- und Trimming-orientierte Entwicklung
- Desktop- und Mobile-Projektvorlagen

## Architektur

Sasogine trennt wiederverwendbare Engine-Funktionalität von plattformspezifischen Diensten und Grafik-Backends.

```mermaid
flowchart TD
    A[Spiele und Anwendungen] --> B[Sasogine Controls]
    A --> C[Sasogine Toolkit]
    A --> D[Sasogine Documents]
    A --> E[Sasogine Core]
    B --> E
    C --> E
    D --> E
    E --> F[Plattformdienste]
    E --> G[Grafik-Backends]
    G --> H[MonoGame]
```

| Modul | Verantwortungsbereich |
|---|---|
| Basic | Anwendungslebenszyklus, Szenen, Komponenten, Rendering, Eingabe, Audio und Ressourcen |
| Controls | UI-Framework, Layouts, Gestaltung, Eingabe und Rendering |
| Toolkit | Wiederverwendbare Werkzeuge und Anwendungsfunktionen |
| Documents | Dokument- und Definitionsintegration |
| Scripting | Skripting-Infrastruktur |
| Platforms | Betriebssystem- und Geräteintegration |
| Backends | Integration der Grafik-Backends |
| Templates | Projekterstellung und Anwendungsstruktur |
| Analyzers | Compile-Time-Analyse und generierte Metadaten |

Die Architektur verwendet explizite Dienstgrenzen und bevorzugt wiederverwendbare Engine-Funktionalität gegenüber anwendungsspezifischen Sonderlösungen.

Die aktuelle Entwicklungsversion etabliert außerdem Commands und Requests als Architekturkonventionen.

Siehe [Architekturrichtlinien](PROGRAMMING_ARCHITECTURE_GUIDELINES_DE.md).

## Sasogine Controls

Sasogine Controls ist ein eigenständiges Benutzeroberflächen-Framework innerhalb der Engine. Es rendert direkt über die Grafik-Infrastruktur der Engine und benötigt kein externes Desktop-UI-Framework.

Es eignet sich für Spieloberflächen, HUDs, Menüs, Editoren, Inspektoren und grafische Werkzeuge.

### Benutzeroberflächen-Funktionen

- Schaltflächen, Beschriftungen, Texteingabe und Auswahlsteuerelemente
- Listen, Baumansichten, Scrollcontainer und Menüs
- Layoutcontainer und Workspace-Verwaltung
- Tastatur-, Maus-, Touch- und Fokusverwaltung
- Eigene Controls und wiederverwendbare Control-Komposition
- Styled Properties und typisierte Metadaten
- Skins und wiederverwendbare visuelle Definitionen
- Brush-basierte Gestaltung
- NinePatch-Rendering und Texturatlanten
- DPI-berücksichtigende Layouts und Skalierung
- Gebündeltes UI-Rendering
- Compile-Time-Metadatengenerierung

Das Styling- und Metadatensystem ist darauf ausgelegt, Laufzeit-Reflection zu minimieren und Native AOT sowie Trimming zu unterstützen.

Siehe das [Controls-Beispiel](Examples/Intermediate.05.Controls/) und das [Editor-Beispiel](Examples/Advanced.03.Editor/).

## Rendering

Sasogine stellt wiederverwendbare Rendering-Infrastruktur für Spiele und grafische Anwendungen bereit.

Das Rendering-System umfasst Sprite- und Shape-Batching, Geometrie, Texturen, Shader-Integration und dediziertes UI-Batching.

Sasogine Controls unterstützt FrameBatch-Rendering mit Multi-Texture-Batching auf geeigneten Grafikpfaden.

Die Grafikfunktionen hängen vom gewählten Backend und dessen MonoGame-Implementierung ab.

## Plattformen und Grafik-Backends

| Plattform | Grafikintegration | Verfügbarkeit |
|---|---|---|
| Windows | DesktopGL / OpenGL | Vorhandenes Backend |
| Windows | WindowsDX / DirectX 11 | Vorhandenes Backend |
| Windows | WindowsDX12 / DirectX 12 | Preview-Backend |
| Windows | DesktopVK / Vulkan | Preview-Backend |
| Linux | DesktopGL / OpenGL | Vorhandenes Backend |
| Linux | DesktopVK / Vulkan | Preview-Backend |
| macOS | DesktopGL / OpenGL | Vorhandenes Backend |
| macOS | DesktopVK / Vulkan-Runtime | Preview-Integration |
| Android | MonoGame Android | Plattformprojekt |
| iOS | MonoGame iOS | Plattformprojekt |
| Webbrowser | WebAssembly | Experimentelle Unterstützung geplant |
| Apple-Plattformen | Metal | Geplant |

Das Repository enthält Plattform- und Backend-Implementierungen in unterschiedlichen Entwicklungsstadien. Ihr Vorhandensein bedeutet nicht, dass alle Funktionen vollständig unterstützt oder produktionsreif sind.

Mobile Veröffentlichungen erfordern die entsprechenden .NET-Workloads und Plattform-SDKs.

## Native AOT und Performance

Sasogine wird unter Berücksichtigung von Native AOT und Trimming entwickelt.

Die Engine bevorzugt typisierte Metadaten, Compile-Time-Generierung, wiederverwendbare Puffer und vorhersehbares Allokationsverhalten.

Performance-Messungen werden getrennt vom Implementierungscode verwaltet, damit Ergebnisse unter definierten Bedingungen reproduziert und bewertet werden können.

### Controls-Benchmarks

Das Repository enthält UI-Benchmarks zum Vergleich verschiedener Rendering-Ansätze und MonoGame-UI-Bibliotheken.

Die Benchmarks umfassen statische Oberflächen, Layoutänderungen und dynamische Control-Aktualisierungen unter JIT und Native AOT.

Ein archivierter Benchmark vom 27. Dezember 2026 ermittelte folgende wiederkehrende verwaltete Speicherallokationen für Sasogine FrameBatch im dynamischen Szenario:

| Schaltflächen | JIT | Native AOT |
|---:|---:|---:|
| 100 | 0 B/Frame | 64 B/Frame |
| 1.000 | 0 B/Frame | 64 B/Frame |
| 5.000 | 0 B/Frame | 288 B/Frame |

Diese Ergebnisse beschreiben eine konkrete Benchmark-Konfiguration und sind keine allgemeine Performance-Garantie.

Die Untersuchung identifizierte wiederkehrende Allokationen bei MonoGame-OpenGL-Buffer-Uploads durch Marshal.SizeOf unter Native AOT.

- [Benchmark-Projekte](Benchmarks/)
- [Archivierte Benchmark-Ergebnisse](Benchmarks/Controls.FrameBatch/Results/2026-12-27/)
- [Allokationsanalyse](https://github.com/sachssoft/Sasogine/issues/127)
- [Allokationsoptimierung](https://github.com/sachssoft/Sasogine/issues/132)

Vollständig allokationsfreie Ausführung über alle Backends hinweg bleibt ein Entwicklungsziel.

## Einstieg

Installiere das für dein Projekt benötigte .NET-SDK. Zum Kompilieren des aktuellen Repositorys wird ein kompatibles .NET-10-SDK benötigt.

### Projektvorlagen

Installiere das Sasogine-Vorlagenpaket:

```sh
dotnet new install Sachssoft.Sasogine.Templates::0.16.0-alpha
dotnet new list sasogine
```

Die Vorlagensammlung umfasst:

| Vorlage | Verwendungszweck |
|---|---|
| CrossPlatform | Gemeinsame Anwendung mit mehreren Plattformzielen |
| Desktop | Desktop-Spiele und Anwendungen |
| EditorDesktop | Desktop-Editoren und grafische Werkzeuge |
| Mobile | Android- und iOS-Anwendungen |
| Empty | Minimale Anwendungsgrundlage |
| EmptyScene | Minimale szenenorientierte Grundlage |

Die Vorlagenliste zeigt die verfügbaren Kurznamen und Konfigurationsoptionen.

### NuGet-Pakete

Wähle für ein bestehendes Projekt die benötigten Engine-Module und das passende Grafik-Backend aus.

```sh
dotnet add package Sachssoft.Sasogine --version 0.16.0-alpha
dotnet add package Sachssoft.Sasogine.Controls --version 0.16.0-alpha
```

Eine kompatible Plattform und ein Grafik-Backend müssen zusätzlich konfiguriert werden.

#### Bibliotheken

| Package | Beschreibung | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [C](https://www.nuget.org/packages/C) | r | [![NuGet](https://img.shields.io/nuget/vpre/C)](https://www.nuget.org/packages/C) | [![Downloads](https://img.shields.io/nuget/dt/C)](https://www.nuget.org/packages/C) |
| [B](https://www.nuget.org/packages/B) | s | [![NuGet](https://img.shields.io/nuget/vpre/B)](https://www.nuget.org/packages/B) | [![Downloads](https://img.shields.io/nuget/dt/B)](https://www.nuget.org/packages/B) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [U](https://www.nuget.org/packages/U) | e | [![NuGet](https://img.shields.io/nuget/vpre/U)](https://www.nuget.org/packages/U) | [![Downloads](https://img.shields.io/nuget/dt/U)](https://www.nuget.org/packages/U) |
| [B](https://www.nuget.org/packages/B) | n | [![NuGet](https://img.shields.io/nuget/vpre/B)](https://www.nuget.org/packages/B) | [![Downloads](https://img.shields.io/nuget/dt/B)](https://www.nuget.org/packages/B) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [R](https://www.nuget.org/packages/R) | u | [![NuGet](https://img.shields.io/nuget/vpre/R)](https://www.nuget.org/packages/R) | [![Downloads](https://img.shields.io/nuget/dt/R)](https://www.nuget.org/packages/R) |
| [W](https://www.nuget.org/packages/W) | e | [![NuGet](https://img.shields.io/nuget/vpre/W)](https://www.nuget.org/packages/W) | [![Downloads](https://img.shields.io/nuget/dt/W)](https://www.nuget.org/packages/W) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [D](https://www.nuget.org/packages/D) | c | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [D](https://www.nuget.org/packages/D) | k | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [S](https://www.nuget.org/packages/S) | r | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [S](https://www.nuget.org/packages/S) | r | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |

#### Grafik-Backends

| Package | Beschreibung | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [O](https://www.nuget.org/packages/O) | e | [![NuGet](https://img.shields.io/nuget/vpre/O)](https://www.nuget.org/packages/O) | [![Downloads](https://img.shields.io/nuget/dt/O)](https://www.nuget.org/packages/O) |
| [O](https://www.nuget.org/packages/O) | e | [![NuGet](https://img.shields.io/nuget/vpre/O)](https://www.nuget.org/packages/O) | [![Downloads](https://img.shields.io/nuget/dt/O)](https://www.nuget.org/packages/O) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [V](https://www.nuget.org/packages/V) | l | [![NuGet](https://img.shields.io/nuget/vpre/V)](https://www.nuget.org/packages/V) | [![Downloads](https://img.shields.io/nuget/dt/V)](https://www.nuget.org/packages/V) |
| [V](https://www.nuget.org/packages/V) | l | [![NuGet](https://img.shields.io/nuget/vpre/V)](https://www.nuget.org/packages/V) | [![Downloads](https://img.shields.io/nuget/dt/V)](https://www.nuget.org/packages/V) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [D](https://www.nuget.org/packages/D) | r | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [D](https://www.nuget.org/packages/D) | r | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [D](https://www.nuget.org/packages/D) | r | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |
| [D](https://www.nuget.org/packages/D) | r | [![NuGet](https://img.shields.io/nuget/vpre/D)](https://www.nuget.org/packages/D) | [![Downloads](https://img.shields.io/nuget/dt/D)](https://www.nuget.org/packages/D) |

#### Plattformbibliotheken

| Package | Beschreibung | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [W](https://www.nuget.org/packages/W) | n | [![NuGet](https://img.shields.io/nuget/vpre/W)](https://www.nuget.org/packages/W) | [![Downloads](https://img.shields.io/nuget/dt/W)](https://www.nuget.org/packages/W) |
| [W](https://www.nuget.org/packages/W) | n | [![NuGet](https://img.shields.io/nuget/vpre/W)](https://www.nuget.org/packages/W) | [![Downloads](https://img.shields.io/nuget/dt/W)](https://www.nuget.org/packages/W) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [L](https://www.nuget.org/packages/L) | n | [![NuGet](https://img.shields.io/nuget/vpre/L)](https://www.nuget.org/packages/L) | [![Downloads](https://img.shields.io/nuget/dt/L)](https://www.nuget.org/packages/L) |
| [L](https://www.nuget.org/packages/L) | n | [![NuGet](https://img.shields.io/nuget/vpre/L)](https://www.nuget.org/packages/L) | [![Downloads](https://img.shields.io/nuget/dt/L)](https://www.nuget.org/packages/L) |
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [m](https://www.nuget.org/packages/m) | c | [![NuGet](https://img.shields.io/nuget/vpre/m)](https://www.nuget.org/packages/m) | [![Downloads](https://img.shields.io/nuget/dt/m)](https://www.nuget.org/packages/m) |
| [m](https://www.nuget.org/packages/m) | c | [![NuGet](https://img.shields.io/nuget/vpre/m)](https://www.nuget.org/packages/m) | [![Downloads](https://img.shields.io/nuget/dt/m)](https://www.nuget.org/packages/m) |

#### Projektvorlagen

| Package | Beschreibung | NuGet | Downloads |
|---|---|---|---|
| [S](https://www.nuget.org/packages/S) | c | [![NuGet](https://img.shields.io/nuget/vpre/S)](https://www.nuget.org/packages/S) | [![Downloads](https://img.shields.io/nuget/dt/S)](https://www.nuget.org/packages/S) |
| [.](https://www.nuget.org/packages/.) | E | [![NuGet](https://img.shields.io/nuget/vpre/.)](https://www.nuget.org/packages/.) | [![Downloads](https://img.shields.io/nuget/dt/.)](https://www.nuget.org/packages/.) |
| [.](https://www.nuget.org/packages/.) | E | [![NuGet](https://img.shields.io/nuget/vpre/.)](https://www.nuget.org/packages/.) | [![Downloads](https://img.shields.io/nuget/dt/.)](https://www.nuget.org/packages/.) |

Die Android- und iOS-Plattformprojekte sind im Repository vorhanden, werden derzeit jedoch nicht als separate NuGet-Pakete veröffentlicht.

[Alle veröffentlichten Sachssoft-Pakete anzeigen](https://www.nuget.org/profiles/tcs-1986).

## Entwicklungswerkzeuge

| Werkzeug | Verwendungszweck |
|---|---|
| [Shader Generator](Tools/SasogineShaderGenerator/) | Shader-Generierung |
| [Texture Converter](Tools/SasogineTextureConverter/) | Texturaufbereitung und Konvertierung |
| [Image Resizer](Tools/SachssoftImageResizer/) | Änderung von Bildgrößen |
| [SVG Converter](Tools/SachssoftSvgConverter/) | SVG-Konvertierung |
| [Roslyn Analyzer](Build/Sachssoft.Sasogine.Analyzers/) | Compile-Time-Validierung und Source-Generierung |

Eine integrierte Kommandozeilen-Werkzeugkette ist für die weitere Entwicklung geplant.

## Beispiele

Das Repository enthält nach Schwierigkeitsgrad organisierte Beispiele.

| Stufe | Themen |
|---|---|
| Anfänger | Anwendungsgrundlagen, Szenen, Texturen, Formen, Text und Audio |
| Fortgeschrittene | Komponenten, Ressourcen, Shader, Geometrie, Controls und Joysticks |
| Experten | Definitionsbindungen, Pakete, Editoren, Inspektion und Performance |

Siehe die vollständige [Beispielsammlung](examples.md).

## Repository-Struktur

```text
Sasogine/
  Assets/       Gemeinsame Ressourcen und Branding
  Benchmarks/   Performance-Messungen
  Build/        Analyzer und Build-Infrastruktur
  Changelog/    Versionsbezogene Änderungen
  Docs/         Technische Dokumentation
  Examples/     Beispielanwendungen
  Projects/     Engine-Module und Plattformintegrationen
  Tests/        Automatisierte Tests
  Tools/        Entwicklungs- und Validierungswerkzeuge
```

## Dokumentation

- [Changelog](CHANGELOG.md)
- [Architekturrichtlinien](PROGRAMMING_ARCHITECTURE_GUIDELINES_DE.md)
- [Programmierstil](CODING_STYLE_DE.md)
- [Anleitung zur Paketerstellung](PackageBuildInstructions_DE.md)
- [Benutzerdefinierte Eigenschaften](Docs/custom_properties_DE.md)
- [Skripting](Docs/scripting_DE.md)
- [Frame Sets](Docs/frame_sets.md)
- [Tile Drawing Tool](Docs/tile_drawing_tool_DE.md)
- [Backend-Konzepte](Docs/backend_concepts.md)

## Roadmap

Die weitere Entwicklung konzentriert sich auf:

- Weitere Controls- und Rendering-Verbesserungen
- Automatisierte Tests und Regressionsvalidierung
- Compile-Time-Definitionsvalidierung
- Erweiterte Lokalisierung und Entwicklungswerkzeuge
- Experimentelle WebAssembly-Unterstützung
- Verbesserungen der Shader-Pipeline
- Integration weiterer Grafik-Backends
- Speichersicherheit und Performanceoptimierung
- Vorbereitung auf die Beta-Entwicklungsphase

Die Roadmap kann sich ändern.

Die aktuelle Planung steht in den [Milestones](https://github.com/sachssoft/Sasogine/milestones) und [Issues](https://github.com/sachssoft/Sasogine/issues).

## Mitwirken

Beiträge, reproduzierbare Fehlerberichte und technisches Feedback sind willkommen.

Bitte beachte vor einer Mitarbeit die [Beitragsrichtlinien](CONTRIBUTING_DE.md) und den [Programmierstil](CODING_STYLE_DE.md).

## Lizenz

Lizenzinformationen stehen in [LICENSE.md](LICENSE.md).

Sasogine wird von Tobias Sachs (Sachssoft) entwickelt.

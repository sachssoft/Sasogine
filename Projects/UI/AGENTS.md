# Sasogine Controls – Codex-Konventionen

Diese Regeln gelten für das Controls-Projekt. Bestehende Architektur und APIs haben Vorrang vor allgemeinen Framework-Mustern. Vor Änderungen betroffene Basisklassen, vorhandene Hilfsfunktionen und Tests untersuchen. Keine unnötigen Neuentwicklungen oder großflächigen Refactorings.

## Struktur und Code-Stil

- Ein benannter Typ pro passend benannter C#-Datei. Keine verschachtelten Typen. Felder, Events, Konstruktoren, handgeschriebene Properties mit Attributen und Methoden gehören gemeinsam in `ControlName.cs`. Partial-Klassen sind nur für tatsächlichen Generatorcode zulässig. Der `ControlMetadataGenerator` erzeugt `ControlName.properties.g.cs` und einmal pro Assembly `ControlMetadataRegistration.g.cs`. Die Property-Dateien werden im Projektmappen-Explorer per `DependentUpon` unter dem Control angezeigt, die Assembly-Registrierung eigenständig. Der Compiler erzeugt die Dateien unter `obj/`. Der Build aktualisiert automatisch nicht kompilierte Explorer-Kopien unter `Generated/`, die weder nach Git gelangen noch manuell bearbeitet werden. Der Registrierungsnamespace entspricht dem punktgetrennten Assembly-Namespace mit dem Suffix `.Generated`, ohne Unterstriche.
- Vorhandene Namespaces beibehalten: `Sachssoft.Engine.Controls` sowie `Styling`, `Layouts`, `Input`, `Drawing`, `Binding`.
- Direkte, klar benannte Control-Properties; keine separaten Control-Konfigurationsklassen oder Attached-Grid-Properties.
- C# kompakt, sauber und gut lesbar formatieren: kurze Ausdrücke in einer Zeile, komplexe Bedingungen und Kontrollfluss sinnvoll umbrechen, logische Abschnitte mit Leerzeilen trennen. Keine unnötigen Abstraktionen oder Duplikate.
- Bestehende öffentliche Verträge möglichst erhalten; Breaking Changes nur bei nachgewiesenem Bedarf.
- Keine Platzhalter, stillschweigend ignorierten Fehler oder ungetesteten Erfolgsmeldungen.

## Enums und gemeinsame Engine-Typen

- Vor jeder neuen Enum zuerst in Sasogine nach einem vorhandenen Typ mit derselben fachlichen Bedeutung suchen. Controls verwendet passende Sasogine-Enums direkt in Properties, Methoden, Styles und Konvertern; keine redundanten Controls-Enums oder Wrapper einführen.
- Nicht nur Namen vergleichen: Werte, Standardwerte, Flags, erlaubte Kombinationen und Verhalten müssen passen. Controls verwendet `StretchMode`, `Orientation`, `LayoutAlignment`, `Placement` und `SortDirection?` aus Sasogine sowie `CurveInterpolation` aus `Sachssoft.Engine.Gameplay.Curves`. Bei Sortierung bedeutet `null` die ursprüngliche Reihenfolge; `LayoutAlignment.Stretch` bleibt ausdrücklich erhalten. Keine alten Controls-Enums erneut einführen und Unterschiede nicht durch Casts oder stillschweigende Ersatzwerte verbergen.
- Allgemein nutzbare Enums ohne Abhängigkeit von Controls gehören in das passende Sasogine-Basismodul und dessen fachlichen Namespace. Controls darf diese Typen verwenden; das Basismodul darf dadurch keine Abhängigkeit von Controls erhalten.
- Gleichartige allgemeine Konzepte zusammenführen, statt sie pro Control neu zu benennen. Insbesondere Orientierung, Platzierung, Sortierung und Bildskalierung auf gemeinsame Typen prüfen. Einen gemeinsamen Typ nur bei tatsächlich gleicher Bedeutung verwenden; keine unnötigen Werte oder unsinnigen Kombinationen in Control-APIs zulassen.
- Eigene Controls-Enums sind erlaubt, wenn kein passender Sasogine-Typ existiert und das Konzept spezifisch für Controls, deren Layout oder Interaktion ist. Keine rein Controls-spezifischen Typen vorsorglich in das Basismodul verschieben.
- Bei Migrationen sämtliche Aufrufer, Beispiele, Style-Konverter, Registrierungen und Serialisierung berücksichtigen. Numerische Werte, gespeicherte Namen und Standardwerte prüfen; Änderungen an öffentlichen APIs und Dateiformaten ausdrücklich benennen. Keine reine numerische Umwandlung zwischen unterschiedlich definierten Enums verwenden.
- Weiterhin ein Enum pro gleichnamiger Datei und englische XML-Dokumentation für Typ und Werte; AOT- und Trimming-Vorgaben gelten unverändert.

## Properties und Styling

- `Element` und vorhandenes `INotifyPropertyChanged`-Muster nutzen: `SetNotify`, gecachte `PropertyChangedEventArgs`, keine überflüssigen Änderungsmeldungen.
- `StyleProperty<T>` für Stylewerte und lokale Overrides verwenden; direkt zugängliche Properties beibehalten.
- `ApplyStyle` explizit überschreiben und Basisklassenimplementierung aufrufen.
- Änderungen gezielt invalidieren, nicht pauschal das gesamte Layout oder Rendering aktualisieren.

### Namenskonvention und Konvertierung von Brushes

- Visuelle Control-Properties verwenden Brush als gemeinsamen Typ.
- Property-Namen beschreiben ihre visuelle Funktion ohne die Suffixe Brush oder Color.
- Einheitliche Namen verwenden, beispielsweise Background, Foreground, Border, Caret, HoverBackground, DisabledForeground und SelectionBackground.
- Zustandsabhängige Properties verwenden einheitliche Zustandspräfixe.
- Echte Farbwerte wie Tint, SelectedColor und ClearColor behalten den Typ Color.
- Die Namenskonvention gilt auch für Config-Properties, Style-Schlüssel, Bindings, XML-Skins und generierte Metadaten.
- Konkrete Brush-Typen behalten das Suffix Brush.
- Keine parallelen Color- und Brush-Properties für dieselbe visuelle Funktion einführen.
- Color- und Brush-Konvertierungen zentral über Extension-Methoden bereitstellen.
- Color.ToBrush() erzeugt einen SolidColorBrush.
- Brush.ToColor() unterstützt ausschließlich eindeutig als Color darstellbare Brushes.
- Brush.TryGetColor() ermöglicht eine sichere Konvertierungsprüfung ohne Ausnahme.
- Keine stillschweigende Ersatzfarbe oder verlustbehaftete Konvertierung verwenden.
- Konvertierungen dürfen keine unnötigen Allokationen innerhalb wiederkehrender Rendering-Pfade verursachen.
- Vorhandene Brush-Infrastruktur wiederverwenden.
- Neue konkrete Brush-Typen erfordern eine separate Genehmigung des Projektinhabers.

## Control- und Style-Metadaten (verbindliche Zielarchitektur)

- Alle nativen Controls und ihre tatsächlich stylefähigen Properties müssen für Entwicklungswerkzeuge zentral registrierbar sein. Die bestehende `UIRegistry` ist dafür zu erweitern; keine parallele Registry pro Werkzeug und keine Abhängigkeit des Sasogine-Basismoduls von Controls einführen.
- Der inkrementelle `ControlMetadataGenerator` gehört ausschließlich in das bestehende Projekt `Sachssoft.Sasogine.Analyzers`. Er erkennt Control-Typen und die Zuordnung öffentlicher Properties zu `StyleProperty<T>` semantisch zur Compilezeit. Keine Runtime-Reflection, keine zusätzliche Generator-Bibliothek und keine manuell doppelt gepflegten Listen. Mehrdeutige Zuordnungen oder ungültige Metadaten müssen nachvollziehbare Compiler-Diagnosen ergeben.
- Die generierte Registrierung berücksichtigt die Control-Vererbung, die bestehenden Factory-Verträge und tatsächlich unterstützte Style-Schlüssel sowie den jeweiligen Werttyp. Abstrakte Controls und Basisklassen liefern Metadaten, aber keine instanziierbare Factory. Eigene und Drittanbieter-Controls müssen über denselben Generator oder eine explizite kompatible Registrierung angebunden werden können. Normale direkte Control-Instanziierung bleibt ohne Registry-Anmeldung möglich.
- `StyleProperty<T>` bleibt die maßgebliche Quelle für Stylefähigkeit und Laufzeitverhalten. Für zusätzliche Metadaten gibt es genau ein optionales kombiniertes `StylePropertyAttribute` auf der öffentlichen Property. Keine separaten Attribute für Kategorie, Bereich, Schrittweite, Editor usw. Das Attribut ist für jede stylefähige Property empfohlen, aber optional; automatisch erkennbare Angaben nicht wiederholen. Ein leeres Attribut ist zulässig.
- Das Attribut kann insbesondere `DisplayName`, `Description`, `Category`, `Order`, `Min`, `Max`, `Step`, `Precision`, `Unit`, `Format`, `Editor`, `DefaultValue`, `IsVisible`, `IsReadOnly`, `IsAdvanced` und `IsNullable` als optionale Metadaten bereitstellen. Nicht gesetzte Angaben müssen von explizit gesetzten Werten unterschieden werden. Typen, Wertebereiche, Formatierung und Einheiten müssen zur Property passen; Metadaten dürfen keine falschen Laufzeitverträge suggerieren.
- `DisplayName`, `Description` und `Category` sind immer fachlich korrektes Englisch nach gebräuchlichen Industriekonventionen. Anzeigenamen werden standardmäßig aus dem Symbolnamen in Title Case erzeugt (etablierte Akronyme wie UI, RGB, RGBA, DPI beibehalten; geeignete Boolean-Präfixe entfernen; Min/Max bei klarer Bedeutung als Minimum/Maximum darstellen). Beschreibungen stammen standardmäßig aus der englischen XML-Dokumentation der Property. Explizite Überschreibungen nur verwenden, wenn der automatisch erzeugte Inhalt nicht passend ist. Einheitliche englische Kategorien verwenden, z. B. Appearance, Layout, Typography, Content, Behavior, Interaction, Rendering, Animation, Accessibility und Advanced.
- Standardwerte automatisch aus semantisch sicher erkennbaren Initialisierungen ableiten. Nicht statisch bestimmbare Werte niemals erfinden; bei Bedarf explizit deklarieren oder als nicht verfügbar kennzeichnen. Klassen-Fallback, geerbter Wert und expliziter Stylewert bleiben getrennt. Min/Max und andere Editor-Hinweise ersetzen nicht die tatsächliche Control-Validierung, insbesondere bei voneinander abhängigen Werten.
- Metadaten einmal pro Typ bereitstellen, nicht pro Control-Instanz; geerbte Metadaten nicht wiederholt speichern. Keine zusätzlichen Allokationen oder Registry-Abfragen in Property-Gettern, Layout, Update oder Draw. Editor-Metadaten nur bei Bedarf aktivieren und vorzugsweise explizit aus normalen Spiel-Builds ausschließbar gestalten; Native-AOT-/Trimming-Eignung durch tatsächliche Publish-Prüfungen belegen.
- Controls Designer und View Layouter verwenden dieselben zentralen Metadaten, ohne den Engine-Kern oder das Controls-Modul von den Werkzeugen abhängig zu machen. Controls Designer zeigt automatisch alle registrierten stylefähigen (einschließlich geerbten) Eigenschaften mit typgerechten Editoren an; View Layouter darf zusätzlich dafür freigegebene normale Control-Properties anzeigen. Nicht stylefähige Properties dürfen nicht als Style-Properties ausgegeben werden.
- Im Skin-Inspector erhält jede registrierte Style-Property eine Checkbox für die explizite Definition im ausgewählten Style. Standardmäßig deaktiviert und mit gesperrtem Editor sowie sichtbarem effektiven geerbten/Fallback-Wert; bereits im XML definierte Attribute sind aktiviert. Aktivieren übernimmt initial den bisherigen effektiven Wert; Deaktivieren entfernt nur die lokale Style-Definition und stellt die Vererbung wieder her. Auch explizite Standardwerte bleiben bei aktivierter Checkbox gespeichert. Nur aktivierte Attribute werden im Skin-XML geschrieben. Änderungen aktualisieren die Preview. Kein „Add Property“ für registrierte Properties; unbekannte vorhandene XML-Daten dürfen nicht stillschweigend entfernt werden.
- Testabdeckung für native und eigene Controls, Vererbung, semantische Property-Zuordnung, Generator-Diagnosen, typisierte Werte, Standardwert-/Override-Unterscheidung, XML-Roundtrip und Native-AOT-Publish vorsehen. Diese Zielarchitektur ist kein Nachweis bereits implementierter Funktionen.

## Control-Hierarchie, Items und Templates

- Vorhandenes `ContentControl` weiterverwenden, nicht parallel neu implementieren.
- Fehlende gemeinsame Grundlagen gezielt ergänzen: `HeaderedContentControl`, `ItemsControl` und nur bei echtem Bedarf `HeaderedItemsControl`.
- `GroupBox`, `Expander`, `ListBox`, `ComboBox`, `TreeView` und ähnliche Controls auf gemeinsame Mechanismen prüfen; ihre bestehenden Funktionen und Optimierungen erhalten.
- `ItemsControl`: `Items`, `ItemsSource`, `ItemTemplate` und bei Bedarf `ItemsPanel` klar definieren; direkte Items und Datenquelle dürfen nicht widersprüchlich sein.
- Quellen über passende allgemeine Schnittstellen anbinden, insbesondere `IEnumerable` und `INotifyCollectionChanged`. Keine Abhängigkeit von `ObservableCollection<T>` vorschreiben: Sasogine besitzt bereits umfangreichere Collection-Funktionen.
- Collection-Änderungen (`Add`, `Remove`, `Replace`, `Move`, `Reset`) korrekt und möglichst inkrementell verarbeiten; keine unnötige Neuerzeugung aller Items.
- Templates über ein schlankes `ITemplate`-Konzept und explizite, typisierte Factory-Delegates. Bei Bedarf `ContentTemplate`, `HeaderTemplate` und `ItemTemplate` unterscheiden. Keine Reflection oder versteckte Aktivierung.
- Eigentümerschaft, Parent/Child-Beziehungen, DataContext, Templatewechsel und Abmeldung von Events eindeutig behandeln.
- Sichtbarkeitsoptimierung, Virtualisierung und Recycling bestehender Controls nicht durch eine allgemeine ItemsControl-Implementierung verschlechtern. Nicht jedes Daten-Item muss zwingend ein vollständiges Child-Control erzeugen.

## Schlanke MVVM-Schnittstellen

- `INotifyPropertyChanged`, `INotifyCollectionChanged` und `ICommand` unterstützen; bestehende Sasogine-Binding-Funktionen wiederverwenden.
- `DataContext` nur als notwendige Grundlage für Controls und Templates bereitstellen, einschließlich nachvollziehbarer Vererbung und Aktualisierung.
- Keine eigene umfangreiche MVVM-, Reactive- oder Expression-Engine erstellen. Komplexe MVVM-Aufgaben übernehmen externe Lösungen wie ReactiveUI oder Sasopulse.
- Keine unnötigen Binding-Interfaces und keine spezifische `ObservableCollection`-Pflicht.
- Event-Abonnements beim Wechsel von Quellen, Controls oder Templates zuverlässig lösen.

## AOT, Trimming und Performance

- Native AOT und Trimming sind feste Architekturvorgaben. Keine Runtime-Reflection, Member-Discovery, `Activator.CreateInstance` für unbekannte Typen oder Runtime-Codegenerierung.
- Explizite Delegates und vorhandene registrierte Factories bevorzugen; keine neuen Reflection-Abhängigkeiten über Templates, Bindings oder Serialisierung einführen.
- `Workspace.Update` verarbeitet Input und Bindings in festgelegter Reihenfolge; `Draw` darf keine Zustands-, Binding- oder Layoutänderungen auslösen.
- Measure/Arrange, Dirty Flags, Caching, Clipping, Batching und vorhandene Renderer-Optimierungen beachten.
- SpriteBatch nicht pauschal verbieten, sondern nur sinnvoll einsetzen; Effizienz anhand von Messungen bewerten.
- Im wiederkehrenden Update-/Draw-Pfad unnötige Allokationen und Arbeit vermeiden.
- Keine unbelegten Performance-Vergleiche mit Myra, Gum oder ImGui als Tatsachen darstellen.

## Vollständige XML-Dokumentation

- Alle öffentlichen und geschützten Typen, Konstruktoren, Member, Events und Enum-Werte auf **Englisch** mit aussagekräftiger XML-Dokumentation versehen.
- `<summary>` erklärt Zweck und tatsächliches Verhalten, nicht nur den Namen. Passende `<param>`, `<typeparam>`, `<returns>`, `<exception>`, `<remarks>` und ggf. `<example>`/`<see>` ergänzen.
- Bei Properties insbesondere Änderungsverhalten, null-Werte, Vererbung oder Einschränkungen erläutern, wenn relevant.
- Bei Overrides und Interface-Implementierungen `<inheritdoc/>` nur verwenden, wenn die geerbte Dokumentation tatsächlich ausreichend ist.
- Dokumentation nach jeder Verhaltensänderung synchron halten.

## Prüfung und Vorgehensweise

- Vor Umsetzung nach bestehenden äquivalenten Mechanismen suchen. Kleinste passende Änderung wählen.
- Build, relevante Tests und vorhandenes Layout-/Allokations-Prüfprogramm ausführen, soweit in der Umgebung möglich.
- Besonders Collection-Änderungen, Items- und Templatewechsel, DataContext, Commands sowie Event-Abmeldungen prüfen.
- Native AOT durch **tatsächlichen NativeAOT-Publish** prüfen; `<IsAotCompatible>true</IsAotCompatible>` allein ist kein Nachweis. Trimming-Warnungen untersuchen statt unterdrücken.
- Performance getrennt für Erstellung, Layout, Update und Draw messen; z. B. 1.000 und 5.000 Controls mit reproduzierbarem Aufbau. Werte nur als Benchmark bezeichnen, wenn wirklich gemessen.
- Abschließend kurz nennen: geänderte Dateien, umgesetztes Verhalten, ausgeführte Prüfungen und offene Punkte.

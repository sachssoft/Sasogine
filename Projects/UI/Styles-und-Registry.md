# Styles und optionale Factories

Siehe [Architektur.md](Architektur.md) für StyleProperty, MVVM und Workspace-Lebenszyklus.

Styles enthalten zentrale String-Schlüssel und String-Werte, werden aber ausdrücklich von den jeweiligen Controls verarbeitet. `StyleId` wählt einen zentralen Style. Lokale Propertyzuweisungen bleiben erhalten; `ResetStyleProperty` übernimmt wieder den aktuellen Stylewert. Die Vererbung basiert auf `BasedOn`; unbekannte Basen und Zyklen werden zurückgewiesen.

Reine Layout-Container (`Panel`, `StackPanel`, `WrapPanel`, `Grid`, `Canvas`, `EdgePanel`, `TiledPanel`, `AdaptiveTilePanel` und virtuelle Layout-Panels) haben keinen impliziten Standard-Style (`DefaultStyleName = null`). Ihre Layout-Standardwerte kommen aus den Klassen. Ein ausdrücklich zugewiesener `StyleId` bleibt möglich; bisherige benannte Layout-Styles bleiben als explizite Basen kompatibel. Layouts zeichnen weiterhin keine Skin-Flächen oder Rahmen. Für sichtbare Umrandungen ist `Border` vorgesehen. Die Font-Vererbung bleibt unabhängig davon erhalten.

Die Workspace besitzt ihre eigene Stylesammlung und automatische Standard-Factories. Der Kunde muss keine Registry anlegen. Normales `new Button()` oder ein eigenes `new MyControl()` braucht keine Factory. Nur für das Erstellen über einen Stringnamen wird optional `root.Registry.Register("MyControl", static () => new MyControl())` verwendet.

Converter bleiben ausdrücklich registrierte, generisch typisierte Delegates. Es gibt keine Runtime-Reflection und keine Property-Metadatenbank für die tatsächliche Style-Anwendung. Entwicklungswerkzeuge können optional die vom Source Generator erzeugten Property-Metadaten über `UIRegistry.Metadata` abrufen. Der Skin verwendet weiterhin den vorhandenen PNG-Atlas und XML-Dateien.

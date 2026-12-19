# Sasogine – NuGet Release

Kurzanleitung zum Erstellen und Veröffentlichen der Sasogine-Pakete.

> Alle PowerShell-Befehle im Sasogine-Hauptordner ausführen.
> Android und iOS sind aktuell vom Release ausgesetzt.

## 1. Version prüfen

Die Version steht in `Sachssoft.Sasogine.Package.props`. Beispiel für das nächste Release:

```xml
<VersionPrefix>0.15.0</VersionPrefix>
<VersionSuffix>alpha</VersionSuffix>
```

Ergebnis: `0.15.0-alpha`

Vor einem neuen Release:

- Paketversion anpassen.
- Aktive Versionsdatei unter `Changelog/` finalisieren.
- Geplante Versionsdatei auf die genaue Release-Version umbenennen.
- Veröffentlichungsdatum eintragen.
- Versionsübersicht und Dateilink in `CHANGELOG.md` aktualisieren.
- Changelog-Regeln aus `AGENTS.md` prüfen.
- Bereits veröffentlichte Versionsdateien unverändert lassen.

## 2. Alte Pakete löschen

```powershell
Remove-Item .\Packages\*.nupkg, .\Packages\*.snupkg -ErrorAction SilentlyContinue
```

Damit enthält `Packages` keine Dateien eines alten Releases.

## 3. Restore und Build

```powershell
dotnet restore .\Sachssoft.Sasogine.slnx
dotnet build .\Sachssoft.Sasogine.slnx -c Release
```

Der Release-Build erzeugt die NuGet-Pakete automatisch im Ordner `Packages`.

Der Build muss erfolgreich sein.

## 4. Pakete prüfen

```powershell
Get-ChildItem .\Packages\*.nupkg
```

Aktuell werden veröffentlicht:

- `Sachssoft.Sasogine`
- `Sachssoft.Sasogine.Documents`
- `Sachssoft.Sasogine.Toolkit`
- `Sachssoft.Sasogine.Platform.Windows`
- `Sachssoft.Sasogine.Platform.Linux`
- `Sachssoft.Sasogine.Platform.MacOs`
- `Sachssoft.Sasogine.DesktopGL`
- `Sachssoft.Sasogine.DesktopVK`
- `Sachssoft.Sasogine.WindowsDX`
- `Sachssoft.Sasogine.WindowsDX12`

Prüfen, ob Version und Paketnamen stimmen.

Das freigegebene Sasogine-Icon befindet sich unter `Assets/Logo/sasogine-logo.png` (128 × 128 Pixel, transparenter Hintergrund). Prüfen, ob jedes `.nupkg` das Icon im Hauptverzeichnis enthält und die `.nuspec` darauf verweist:

```powershell
Add-Type -AssemblyName System.IO.Compression.FileSystem
$packages = @(Get-ChildItem .\Packages\*.nupkg)
if ($packages.Count -eq 0) { throw 'No NuGet packages found.' }
foreach ($package in $packages) {
    $zip = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
    try {
        if (-not $zip.GetEntry('sasogine-logo.png')) {
            throw "Missing package icon: $($package.Name)"
        }
        $nuspec = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
        if (-not $nuspec) { throw "Missing nuspec: $($package.Name)" }
        $reader = [System.IO.StreamReader]::new($nuspec.Open())
        try { [xml]$metadata = $reader.ReadToEnd() } finally { $reader.Dispose() }
        if ($metadata.package.metadata.icon -ne 'sasogine-logo.png') {
            throw "Invalid icon metadata: $($package.Name)"
        }
        Write-Host "OK: $($package.Name)"
    } finally { $zip.Dispose() }
}
```

Bei einem Fehler in der Icon-Prüfung nicht veröffentlichen.

## 5. NuGet API-Key setzen

```powershell
$env:NUGET_API_KEY = "YOUR_NUGET_API_KEY"
```

Den API-Key niemals im Repository speichern.

## 6. Alle Pakete veröffentlichen

```powershell
Get-ChildItem .\Packages\*.nupkg | % { dotnet nuget push $_ --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate }
```

Diesen Befehl nur ausführen, wenn im Ordner `Packages` wirklich nur die Pakete des aktuellen Releases liegen.

## 7. Release prüfen

Nach dem Upload auf NuGet.org kurz prüfen:

- richtige Version
- richtige Pakete
- richtige Abhängigkeiten
- neues türkisfarbenes Paket-Icon mit Homotherium und Zahnrad

## 8. Git-Tag erstellen

Beispiel für Version `0.15.0-alpha`:

```powershell
git tag v0.15.0-alpha
git push origin v0.15.0-alpha
```

## Bei Restore-Problemen

Nur bei Problemen mit NuGet ausführen:

```powershell
dotnet nuget locals all --clear
dotnet restore .\Sachssoft.Sasogine.slnx --no-cache
```

## Kurzfassung

Zuerst Pakete erstellen und auflisten:

```powershell
Remove-Item .\Packages\*.nupkg, .\Packages\*.snupkg -ErrorAction SilentlyContinue
dotnet restore .\Sachssoft.Sasogine.slnx
dotnet build .\Sachssoft.Sasogine.slnx -c Release
Get-ChildItem .\Packages\*.nupkg
```

Vor Veröffentlichung die Prüfungen aus Schritt 4 abschließen:

```powershell
$env:NUGET_API_KEY = "YOUR_NUGET_API_KEY"
Get-ChildItem .\Packages\*.nupkg | % { dotnet nuget push $_ --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate }
```

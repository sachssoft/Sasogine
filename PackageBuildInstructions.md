# Sasogine – NuGet Release

Short guide for building and publishing the Sasogine packages.

> Run all PowerShell commands from the Sasogine repository root.
> Android and iOS are currently excluded from the release.

## 1. Check the version

The version is defined in `Sachssoft.Sasogine.Package.props`. Example for the upcoming release:

```xml
<VersionPrefix>0.15.0</VersionPrefix>
<VersionSuffix>alpha</VersionSuffix>
```

Result: `0.15.0-alpha`

Before a new release:

- Update the package version.
- Finalize the active version file in `Changelog/`.
- Rename the planned version file to the exact release version.
- Set the release date in the version heading.
- Update the version table and file link in the root `CHANGELOG.md`.
- Validate the version file against the changelog rules in `AGENTS.md`.
- Preserve all previously released version files.

## 2. Delete old packages

```powershell
Remove-Item .\Packages\*.nupkg, .\Packages\*.snupkg -ErrorAction SilentlyContinue
```

This prevents packages from an older release from being published accidentally.

## 3. Restore and build

```powershell
dotnet restore .\Sachssoft.Sasogine.slnx
dotnet build .\Sachssoft.Sasogine.slnx -c Release
```

The Release build automatically creates the NuGet packages in the `Packages` directory.

The build must succeed.

## 4. Check the packages

```powershell
Get-ChildItem .\Packages\*.nupkg
```

Currently published packages:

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

Check that the package names and version are correct.

The approved Sasogine icon is `Assets/Logo/sasogine-logo.png` (128 × 128 px, transparent background). Check that every `.nupkg` contains the icon at its root and that its `.nuspec` references it:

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

Do not publish if any icon check fails.

## 5. Set the NuGet API key

```powershell
$env:NUGET_API_KEY = "YOUR_NUGET_API_KEY"
```

Never store the API key in the repository.

## 6. Publish all packages

```powershell
Get-ChildItem .\Packages\*.nupkg | % { dotnet nuget push $_ --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate }
```

Run this only when the `Packages` directory contains packages for the current release only.

## 7. Check the release

After uploading, check NuGet.org for:

- correct version
- correct packages
- correct dependencies
- the new turquoise Homotherium and gear package icon

## 8. Create the Git tag

Example for version `0.15.0-alpha`:

```powershell
git tag v0.15.0-alpha
git push origin v0.15.0-alpha
```

## If restore fails

Use this only when NuGet restore has problems:

```powershell
dotnet nuget locals all --clear
dotnet restore .\Sachssoft.Sasogine.slnx --no-cache
```

## Short version

Build and list the packages first:

```powershell
Remove-Item .\Packages\*.nupkg, .\Packages\*.snupkg -ErrorAction SilentlyContinue
dotnet restore .\Sachssoft.Sasogine.slnx
dotnet build .\Sachssoft.Sasogine.slnx -c Release
Get-ChildItem .\Packages\*.nupkg
```

Complete the checks in step 4 before publishing:

```powershell
$env:NUGET_API_KEY = "YOUR_NUGET_API_KEY"
Get-ChildItem .\Packages\*.nupkg | % { dotnet nuget push $_ --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate }
```

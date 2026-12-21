# Validates Sasogine version identifiers and changelog consistency.

$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$errors = [System.Collections.Generic.List[string]]::new()

$versionPattern = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)-alpha$'

$legacyVersions = @(
    '0.0.3.1-alpha'
    '0.0.4.1-alpha'
    '0.0.5.1-alpha'
    '0.1.4.1-alpha'
    '0.1.5.1-alpha'
)

function Test-VersionIdentifier {
    param(
        [string]$Version,
        [bool]$AllowLegacy = $false
    )

    return ($Version -cmatch $versionPattern) -or
        ($AllowLegacy -and $Version -cin $legacyVersions)
}

$indexPath = Join-Path $root "CHANGELOG.md"
$changelogPath = Join-Path $root "Changelog"
$packagePath = Join-Path $root "Sachssoft.Sasogine.Package.props"

$versions = @{}
$plannedVersions = @()
$inHistory = $false

foreach ($line in Get-Content -LiteralPath $indexPath) {
    if ($line -match '^## Version History\s*$') {
        $inHistory = $true
        continue
    }

    if (!$inHistory) {
        continue
    }

    if ($line -match '^#{1,2}\s') {
        break
    }

    if ($line -notmatch '^\s*\|') {
        continue
    }

    if ($line -match '^\s*\|\s*Version\s*\|' -or
        $line -match '^\s*\|[\s:|-]+\|\s*$') {
        continue
    }

    if ($line -notmatch '^\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*\[Changes\]\(([^)]+)\)\s*\|\s*$') {
        $errors.Add("CHANGELOG.md: Invalid version row: $line")
        continue
    }

    $version = $Matches[1].Trim()
    $status = $Matches[2].Trim()
    $link = $Matches[3].Trim()

    if (!(Test-VersionIdentifier $version ($status -cne 'Planned'))) {
        $errors.Add("CHANGELOG.md: Invalid version identifier: $version")
    }

    if ($versions.ContainsKey($version)) {
        $errors.Add("CHANGELOG.md: Duplicate version: $version")
        continue
    }

    $versions[$version] = $status

    if ($link -cne "Changelog/$version.md") {
        $errors.Add("CHANGELOG.md: Incorrect link for $version")
    }

    if ($status -ceq 'Planned') {
        $plannedVersions += $version
    }
    else {
        $date = [datetime]::MinValue

        if (![datetime]::TryParseExact(
            $status,
            'yyyy-MM-dd',
            [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::None,
            [ref]$date
        )) {
            $errors.Add("CHANGELOG.md: Invalid release date for $version")
        }
    }

    $path = Join-Path $changelogPath "$version.md"

    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
        $errors.Add("Missing changelog file: $version.md")
        continue
    }

    $heading = Get-Content -LiteralPath $path -TotalCount 1
    $expected = "## [$version] - $status"

    if ($status -ceq 'Planned') {
        if ($heading -cne $expected) {
            $errors.Add("${version}.md: Invalid planned version heading.")
        }
    }
    elseif ($heading -cne $expected -and
        !$heading.StartsWith("$expected (", [StringComparison]::Ordinal)) {
        $errors.Add("${version}.md: Version or release date mismatch.")
    }
}

if (!$inHistory -or $versions.Count -eq 0) {
    $errors.Add("CHANGELOG.md: Missing or empty version history.")
}

foreach ($file in Get-ChildItem -LiteralPath $changelogPath -Filter '*.md' -File) {
    $version = $file.BaseName

    if (!(Test-VersionIdentifier $version $true)) {
        $errors.Add("Invalid changelog filename: $($file.Name)")
    }

    if (!$versions.ContainsKey($version)) {
        $errors.Add("Unregistered changelog file: $($file.Name)")
    }
}

[xml]$package = Get-Content -LiteralPath $packagePath -Raw

$prefixNodes = $package.SelectNodes('/Project/PropertyGroup/VersionPrefix')
$suffixNodes = $package.SelectNodes('/Project/PropertyGroup/VersionSuffix')

if ($prefixNodes.Count -ne 1 -or $suffixNodes.Count -ne 1) {
    $errors.Add("Package metadata must contain exactly one VersionPrefix and VersionSuffix.")
}
else {
    $packageVersion = "$($prefixNodes[0].InnerText)-$($suffixNodes[0].InnerText)"

    if (!(Test-VersionIdentifier $packageVersion)) {
        $errors.Add("Invalid Sasogine package version: $packageVersion")
    }

    if (!$versions.ContainsKey($packageVersion)) {
        $errors.Add("Package version missing from changelog: $packageVersion")
    }
}

if ($errors.Count -gt 0) {
    Write-Host "`nVersioning validation failed." -ForegroundColor Red

    foreach ($message in $errors) {
        Write-Host "ERROR: $message" -ForegroundColor Red
    }

    exit 1
}

Write-Host "`nVersioning validation passed." -ForegroundColor Green
Write-Host "Validated versions: $($versions.Count)"
Write-Host "Package version: $packageVersion"
Write-Host "Planned versions: $($plannedVersions -join ', ')"

exit 0
# Verifies compiler analyzer delivery through direct and transitive NuGet package references.
# The package version and output feed are temporary. No release metadata is changed or published.

$ErrorActionPreference = 'Stop'
if (Test-Path Variable:PSNativeCommandUseErrorActionPreference) {
    $PSNativeCommandUseErrorActionPreference = $false
}

$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$version = '0.17.0-alpha.pkgtest.' + [DateTime]::UtcNow.ToString('yyyyMMddHHmmss')
$testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("Sasogine-PackageIntegration-" + [Guid]::NewGuid().ToString('N'))
$feed = Join-Path $testRoot 'feed'
$utf8 = [System.Text.UTF8Encoding]::new($false)
[void][System.IO.Directory]::CreateDirectory($feed)

function Invoke-CheckedDotNet {
    param([string[]]$Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet failed: $($Arguments -join ' ')"
    }
}

function New-ConsumerProject {
    param([string]$Name, [string]$PackageId)

    $directory = Join-Path $testRoot $Name
    [void][System.IO.Directory]::CreateDirectory($directory)
    $project = Join-Path $directory "$Name.csproj"
    $xml = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <PackageId>$Name</PackageId>
    <RestoreAdditionalProjectSources>$([System.Security.SecurityElement]::Escape($feed))</RestoreAdditionalProjectSources>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="$PackageId" Version="$version" />
  </ItemGroup>
</Project>
"@
    [System.IO.File]::WriteAllText($project, $xml, $utf8)
    return $project
}

function Test-Consumer {
    param([string]$Name, [string]$PackageId)

    $project = New-ConsumerProject $Name $PackageId
    $definition = Join-Path (Split-Path $project) 'Definitions'
    [void][System.IO.Directory]::CreateDirectory($definition)
    $source = Join-Path $definition 'ProbeDefinition.cs'
    [System.IO.File]::WriteAllText($source, "namespace PackageProbe.Definitions; public sealed class ProbeDefinition { public int Size { get; set; } = 1; }", $utf8)

    Invoke-CheckedDotNet -Arguments @('build', $project, '-c', 'Release')
    Write-Host "PASS $Name accepts a valid definition."

    [System.IO.File]::WriteAllText($source, "namespace PackageProbe.Definitions; public sealed class ProbeDefinition { public int Size { get; set; } = 1; public void UnauthorizedHelper() { } }", $utf8)
    $output = & dotnet build $project -c Release --no-restore 2>&1
    $exitCode = $LASTEXITCODE
    $output | ForEach-Object { Write-Host $_ }

    if ($exitCode -eq 0 -or ($output -join "`n") -notmatch 'error SASDEF001') {
        throw "FAIL $Name did not reject the unauthorized definition method with SASDEF001."
    }
    Write-Host "PASS $Name rejects an invalid definition."
}

$success = $false
try {
    $core = Join-Path $root 'Projects/Basic/Sachssoft.Sasogine.csproj'
    Invoke-CheckedDotNet -Arguments @('pack', $core, '-c', 'Release', '-o', $feed, "-p:PackageVersion=$version", '-p:GeneratePackageOnBuild=false')

    $package = Join-Path $feed "Sachssoft.Sasogine.$version.nupkg"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($package)
    try {
        $entries = @($archive.Entries | ForEach-Object { $_.FullName })
        foreach ($required in @('analyzers/dotnet/cs/Sachssoft.Sasogine.Analyzers.dll', 'buildTransitive/Sachssoft.Sasogine.targets')) {
            if ($required -cnotin $entries) {
                throw "Missing NuGet entry: $required"
            }
        }
        Write-Host 'PASS Core package contains the analyzer and transitive import.'
    }
    finally {
        $archive.Dispose()
    }

    Test-Consumer 'Sasogine.PackageProbe.Direct' 'Sachssoft.Sasogine'

    $bridgeId = 'Sasogine.PackageProbe.Bridge'
    $bridge = New-ConsumerProject $bridgeId 'Sachssoft.Sasogine'
    Invoke-CheckedDotNet -Arguments @('pack', $bridge, '-c', 'Release', '-o', $feed, "-p:PackageVersion=$version")
    Test-Consumer 'Sasogine.PackageProbe.Transitive' $bridgeId

    $success = $true
    Write-Host 'Package integration passed: all five checks.'
}
finally {
    if ($success) {
        Remove-Item -LiteralPath $testRoot -Recurse -Force
    }
    else {
        Write-Host "Package integration artifacts retained at: $testRoot"
    }
}

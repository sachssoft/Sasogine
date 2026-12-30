[CmdletBinding()]
param([switch] $SkipPublish)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$temp = [IO.Directory]::CreateTempSubdirectory('sasogine-templates-').FullName
$feed = Join-Path $temp 'feed'
$hive = Join-Path $temp 'hive'
$cache = Join-Path $temp 'packages'
$previousLocation = Get-Location

function Invoke-TemplateDotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $args failed with exit code $LASTEXITCODE."
    }
}

function Get-MissingMobileWorkloadReason([string] $Project, [string] $Framework) {
    # Evaluate the target project so the selected SDK checks its actual workload packs.
    $result = Invoke-TemplateDotNet msbuild $Project -nologo '-getItem:MissingWorkloadPack' "-p:TargetFramework=$Framework" "-p:SasogineMobileTargetFramework=$Framework" |
        Out-String | ConvertFrom-Json -AsHashtable
    if ($null -eq $result.Items -or !$result.Items.Contains('MissingWorkloadPack')) {
        throw "MSBuild did not return workload pack information for $Framework."
    }

    $missing = @($result.Items.MissingWorkloadPack | ForEach-Object { $_.Identity })
    if ($missing.Count -gt 0) {
        return "The selected SDK lacks workload packs for $Framework ($($missing -join ', '))"
    }
}

try {
    Set-Location -LiteralPath $root
    [xml] $metadata = Get-Content -LiteralPath 'Sachssoft.Sasogine.Package.props' -Raw
    $prefix = $metadata.SelectSingleNode('/Project/PropertyGroup/VersionPrefix').InnerText
    $suffix = $metadata.SelectSingleNode('/Project/PropertyGroup/VersionSuffix').InnerText
    $version = "$prefix-$suffix"
    $monoGameVersion = $metadata.SelectSingleNode('/Project/PropertyGroup/MonoGameVersion').InnerText
    $androidProject = 'Projects/Platforms/Android/Sachssoft.Sasogine.Platform.Android.csproj'
    $iosProject = 'Projects/Platforms/iOS/Sachssoft.Sasogine.Platform.iOS.csproj'
    $androidSkipReason = Get-MissingMobileWorkloadReason $androidProject 'net10.0-android'
    $iosSkipReason = 'macOS with the iOS workload is required'
    if ($IsMacOS) {
        $iosSkipReason = Get-MissingMobileWorkloadReason $iosProject 'net10.0-ios'
    }

    $packages = @(
        'Templates/Sachssoft.Sasogine.Templates.csproj'
        'Basic/Sachssoft.Sasogine.csproj'
        'Backends/DesktopGL/Sachssoft.Sasogine.DesktopGL.csproj'
        'Platforms/MacOs/Sachssoft.Sasogine.Platform.MacOs.csproj'
        'UI/Sachssoft.Sasogine.Controls.csproj'
    )
    if ($IsWindows) {
        $packages += 'Backends/WindowsDX/Sachssoft.Sasogine.WindowsDX.csproj'
    }
    foreach ($project in $packages) {
        $packOptions = @()
        if ($project -like 'Templates/*') {
            $packOptions += "-p:SasogineTemplateStagingDir=$temp/staging/"
        }
        elseif ($project -notlike 'Basic/*') {
            # The core and analyzer have already been built from this checkout.
            $packOptions += '-p:BuildProjectReferences=false'
        }
        Invoke-TemplateDotNet pack "Projects/$project" -c Release -o $feed '-m:1' '-p:GeneratePackageOnBuild=false' @packOptions
    }

    if (!$androidSkipReason) {
        Invoke-TemplateDotNet pack $androidProject -c Release -o $feed '-m:1' '-p:GeneratePackageOnBuild=false' '-p:BuildProjectReferences=false' '-p:SasogineMobileTargetFramework=net10.0-android'
    }

    if (!$iosSkipReason) {
        Invoke-TemplateDotNet pack $iosProject -c Release -o $feed '-m:1' '-p:GeneratePackageOnBuild=false' '-p:BuildProjectReferences=false' '-p:SasogineMobileTargetFramework=net10.0-ios'
    }

    $config = Join-Path $temp 'NuGet.Config'
    Set-Content -LiteralPath $config -Value @'
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Sachssoft.Sasogine*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
'@
    Invoke-TemplateDotNet new install "$feed/Sachssoft.Sasogine.Templates.$version.nupkg" --debug:custom-hive $hive

    $cases = @(
        @{ Name = 'empty';  Options = @('--Framework', 'net8.0'); Targets = @('src') }
        @{ Name = 'scene';  Options = @('--Framework', 'net9.0', '--Backend', 'DesktopGL'); Targets = @('src') }
        @{ Name = 'desktop'; Options = @('--Backend', 'DesktopGL'); Targets = @('targets/DesktopGL') }
        @{ Name = 'editor'; Options = @('--Backend', 'DesktopGL'); Targets = @('targets/DesktopGL') }
        @{ Name = 'crossplatform'; Options = @(); Targets = @('targets/DesktopGL', 'targets/WindowsDX', 'targets/Android', 'targets/iOS') }
        @{ Name = 'mobile'; Options = @(); Targets = @('src', 'targets/Android', 'targets/iOS') }
    )
    if ($IsWindows) {
        $cases += @{ Name = 'desktop'; Options = @('--Backend', 'WindowsDX'); Targets = @('targets/WindowsDX') }
    }

    $index = 0
    foreach ($case in $cases) {
        $index++
        $name = "Template$index"
        $namespace = "Validation.$name"
        $directory = Join-Path $temp $name
        $options = $case.Options
        Invoke-TemplateDotNet new "sasogine-$($case.Name)" -n $name -o $directory --RootNamespace $namespace --SasogineVersion current @options --debug:custom-hive $hive
        [xml] $properties = Get-Content -LiteralPath "$directory/src/$name.props" -Raw
        if ($properties.Project.PropertyGroup.RootNamespace -cne $namespace) {
            throw "Unexpected root namespace in $name."
        }
        [xml] $versions = Get-Content -LiteralPath "$directory/src/Sasogine.TemplateVersions.props" -Raw
        if ($versions.Project.PropertyGroup.SasogineDefaultVersion -ne $version -or
            $versions.Project.PropertyGroup.SasogineMonoGameVersion -ne $monoGameVersion) {
            throw "Template package version snapshot differs from the engine configuration in $name."
        }

        [xml] $solution = Get-Content -LiteralPath "$directory/$name.slnx" -Raw
        foreach ($reference in $solution.SelectNodes('//Project[@Path]')) {
            if (!(Test-Path -LiteralPath (Join-Path $directory $reference.Path) -PathType Leaf)) {
                throw "Missing solution project $($reference.Path) in $name."
            }
        }
        foreach ($target in $case.Targets) {
            $project = Get-ChildItem -LiteralPath "$directory/$target" -Filter '*.csproj' -File
            if (@($project).Count -ne 1) {
                throw "Expected one project in $name/$target."
            }
            $skip = switch ($target) {
                'targets/Android' { $androidSkipReason }
                'targets/iOS' { $iosSkipReason }
                'targets/WindowsDX' { if (!$IsWindows) { 'Windows is required' } }
            }
            if ($skip) {
                Write-Host "SKIP $name/$target ($skip)"
                continue
            }
            Invoke-TemplateDotNet restore $project.FullName --configfile $config --packages $cache --disable-build-servers -warnaserror
            $configuration = 'Release'
            if ($target -eq 'targets/Android') {
                # The Android development build verifies the launcher and APK with the installed SDK.
                $configuration = 'Debug'
            }
            Invoke-TemplateDotNet build $project.FullName --no-restore -c $configuration --disable-build-servers '-m:1' -warnaserror
            $assets = Get-Content -LiteralPath "$($project.DirectoryName)/obj/project.assets.json" -Raw | ConvertFrom-Json -AsHashtable
            if (!$assets.libraries.Contains("Sachssoft.Sasogine/$version")) {
                throw "The generated project did not resolve the local core package in $name/$target."
            }
            foreach ($package in $assets.libraries.Keys) {
                if ($package -like 'Sachssoft.Sasogine*/*' -and !$package.EndsWith("/$version")) {
                    throw "Unexpected engine package $package in $name/$target."
                }
                if ($package -match '^MonoGame\.(Framework|Runtime)\.' -and !$package.EndsWith("/$monoGameVersion")) {
                    throw "Unexpected MonoGame package $package in $name/$target."
                }
            }
            if (!$SkipPublish -and $case.Name -eq 'desktop') {
                Invoke-TemplateDotNet publish $project.FullName -c Release --disable-build-servers -warnaserror "-p:RestoreConfigFile=$config" "-p:RestorePackagesPath=$cache" -o "$directory/publish"
                $launcher = $project.BaseName
                if ($IsWindows) {
                    $launcher += '.exe'
                }
                if (!(Test-Path -LiteralPath "$directory/publish/$launcher" -PathType Leaf)) {
                    throw "Publish did not produce the launcher for $name/$target."
                }
            }
        }
    }

    & dotnet new sasogine-empty -n Legacy -o "$temp/legacy" --SasogineVersion 0.14.1-alpha --debug:custom-hive $hive
    if ($LASTEXITCODE -eq 0) {
        throw 'The template accepted a version that predates the required platform services.'
    }

    & dotnet new sasogine-desktop -n Invalid -o "$temp/invalid" --Backend Android --debug:custom-hive $hive
    if ($LASTEXITCODE -eq 0) {
        throw 'The desktop template accepted an unsupported Android backend.'
    }
    Write-Host 'Template validation passed.'
}
finally {
    Set-Location -LiteralPath $previousLocation.Path
    $resolvedTemp = (Resolve-Path -LiteralPath $temp).Path
    if ($resolvedTemp -eq $temp -and (Split-Path -Leaf $resolvedTemp) -like 'sasogine-templates-*') {
        Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
    }
}

exit 0

$ErrorActionPreference = 'Stop'

$validator = Join-Path $PSScriptRoot 'Validate-Versioning.ps1'
$hostExe = (Get-Process -Id $PID).Path
$temp = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
$utf8 = [Text.UTF8Encoding]::new($false)

function Write-Text($path, $content) {
    [IO.File]::WriteAllText($path, $content + "`n", $utf8)
}

$index = @"
## Version History

| Version | Release Date | Changelog |
|-|-|-|
| 8.1.0-alpha | Planned | [Changes](Changelog/8.1.0-alpha.md) |
| 8.0.0-alpha | 2026-01-01 | [Changes](Changelog/8.0.0-alpha.md) |
"@

function Test-Case($name, $expected, $mutation) {
    $root = Join-Path $temp ([Guid]::NewGuid().ToString())
    $scripts = Join-Path $root 'Tools/Validation'
    $changelog = Join-Path $root 'Changelog'

    New-Item -ItemType Directory -Force -Path $scripts, $changelog |
        Out-Null

    Copy-Item $validator $scripts

    Write-Text (Join-Path $root 'CHANGELOG.md') $index

    Write-Text (Join-Path $root 'Sachssoft.Sasogine.Package.props') @"
<Project>
    <PropertyGroup>
        <VersionPrefix>8.0.0</VersionPrefix>
        <VersionSuffix>alpha</VersionSuffix>
    </PropertyGroup>
</Project>
"@

    Write-Text (Join-Path $changelog '8.0.0-alpha.md') `
        "## [8.0.0-alpha] - 2026-01-01"

    Write-Text (Join-Path $changelog '8.1.0-alpha.md') `
        "## [8.1.0-alpha] - Planned"

    & $mutation $root

    $script = Join-Path $scripts 'Validate-Versioning.ps1'
    $stdout = Join-Path $root 'stdout.txt'
    $stderr = Join-Path $root 'stderr.txt'

    $process = Start-Process -FilePath $hostExe `
        -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$script`"" `
        -WorkingDirectory $root `
        -RedirectStandardOutput $stdout `
        -RedirectStandardError $stderr `
        -Wait -PassThru

    $passed = $process.ExitCode -eq 0

    if ($passed -ne $expected) {
        Get-Content $stdout, $stderr
        throw "Regression failed: $name"
    }

    Write-Host "PASS: $name" -ForegroundColor Green
}

try {
    Test-Case 'Valid alpha versions' $true {}

    Test-Case 'Incomplete version' $false {
        param($root)
        Write-Text (Join-Path $root 'CHANGELOG.md') `
            ($index.Replace('8.1.0-alpha', '8.1'))
    }

    Test-Case 'Missing alpha suffix' $false {
        param($root)
        Write-Text (Join-Path $root 'CHANGELOG.md') `
            ($index.Replace('8.1.0-alpha', '8.1.0'))
    }

    Test-Case 'Unsupported beta suffix' $false {
        param($root)
        Write-Text (Join-Path $root 'CHANGELOG.md') `
            ($index.Replace('8.1.0-alpha', '8.1.0-beta'))
    }

    Test-Case 'Leading zero' $false {
        param($root)
        Write-Text (Join-Path $root 'CHANGELOG.md') `
            ($index.Replace('8.1.0-alpha', '8.01.0-alpha'))
    }

    Test-Case 'Missing changelog file' $false {
        param($root)
        Remove-Item (Join-Path $root 'Changelog/8.1.0-alpha.md')
    }

    Test-Case 'Unregistered changelog file' $false {
        param($root)
        Write-Text (Join-Path $root 'Changelog/8.2.0-alpha.md') `
            '## [8.2.0-alpha] - Planned'
    }

    Test-Case 'Incorrect heading' $false {
        param($root)
        Write-Text (Join-Path $root 'Changelog/8.1.0-alpha.md') `
            '## [8.1] - Planned'
    }

    Test-Case 'Incorrect release date' $false {
        param($root)
        Write-Text (Join-Path $root 'Changelog/8.0.0-alpha.md') `
            '## [8.0.0-alpha] - 2026-01-02'
    }

    Test-Case 'Incorrect planned status' $false {
        param($root)
        Write-Text (Join-Path $root 'Changelog/8.1.0-alpha.md') `
            '## [8.1.0-alpha] - Unreleased'
    }

    Test-Case 'Incorrect package suffix' $false {
        param($root)
        $file = Join-Path $root 'Sachssoft.Sasogine.Package.props'
        Write-Text $file (
            [IO.File]::ReadAllText($file).Replace(
                '<VersionSuffix>alpha</VersionSuffix>',
                '<VersionSuffix>beta</VersionSuffix>'
            )
        )
    }

    Test-Case 'Unregistered package version' $false {
        param($root)
        $file = Join-Path $root 'Sachssoft.Sasogine.Package.props'
        Write-Text $file (
            [IO.File]::ReadAllText($file).Replace(
                '<VersionPrefix>8.0.0</VersionPrefix>',
                '<VersionPrefix>8.9.0</VersionPrefix>'
            )
        )
    }

    Test-Case 'Duplicate version' $false {
        param($root)
        Write-Text (Join-Path $root 'CHANGELOG.md') (
            $index + "`n" +
            '| 8.0.0-alpha | 2026-01-01 | [Changes](Changelog/8.0.0-alpha.md) |'
        )
    }

    Write-Host 'All versioning regression checks passed.' -ForegroundColor Green
}
finally {
    if (Test-Path $temp) {
        Remove-Item $temp -Recurse -Force
    }
}

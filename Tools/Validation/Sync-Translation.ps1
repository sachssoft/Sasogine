[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)] [string] $Template,
    [Parameter(Mandatory)] [string] $Translation,
    [Parameter(Mandatory)] [ValidatePattern('^[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*$')] [string] $Language,
    [switch] $Write
)

$ErrorActionPreference = 'Stop'

function Read-TranslationXml([string] $Path) {
    $settings = [System.Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try {
        $document = [System.Xml.Linq.XDocument]::Load($reader, [System.Xml.Linq.LoadOptions]::PreserveWhitespace)
        if ($document.Root.Name -cne 'dictionary') {
            throw "Expected a dictionary root in $Path."
        }
        return $document
    }
    finally {
        $reader.Dispose()
    }
}

function Get-TranslationEntries([System.Xml.Linq.XElement] $Container, $Result) {
    foreach ($element in $Container.Elements()) {
        $key = ([string] $element.Attribute('name').Value).Trim()
        if (!$key) {
            throw "Missing name on $($element.Name)."
        }
        if ($element.Name -ceq 'section') {
            Get-TranslationEntries $element $Result
            continue
        }
        if ($element.Name -cnotin @('item', 'asset') -or $element.HasElements) {
            throw "Invalid localization element $($element.Name) for '$key'."
        }
        if (!$Result.TryAdd($key, $element)) {
            throw "Duplicate localization key '$key'."
        }
    }
}

$templatePath = (Resolve-Path -LiteralPath $Template).Path
$translationPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Translation)
if ([IO.Path]::GetExtension($templatePath) -ine '.xdlt' -or [IO.Path]::GetExtension($translationPath) -ine '.xdl') {
    throw 'Expected an .xdlt template and an .xdl translation.'
}
$source = Read-TranslationXml $templatePath
$name = [string] $source.Root.Attribute('name').Value
$sourceLanguage = [string] $source.Root.Attribute('language').Value
if (!$name -or !$sourceLanguage -or $sourceLanguage -ieq $Language) {
    throw 'The template requires a dictionary name and a language distinct from the translation.'
}
$entries = [System.Collections.Generic.Dictionary[string, System.Xml.Linq.XElement]]::new([StringComparer]::OrdinalIgnoreCase)
$previous = [System.Collections.Generic.Dictionary[string, System.Xml.Linq.XElement]]::new([StringComparer]::OrdinalIgnoreCase)
Get-TranslationEntries $source.Root $entries
if (Test-Path -LiteralPath $translationPath -PathType Leaf) {
    $existing = Read-TranslationXml $translationPath
    if ([string] $existing.Root.Attribute('name').Value -cne $name -or [string] $existing.Root.Attribute('language').Value -ine $Language) {
        throw 'The existing translation has a different dictionary name or language.'
    }
    Get-TranslationEntries $existing.Root $previous
}

$output = [System.Xml.Linq.XElement]::new([System.Xml.Linq.XName]::Get('dictionary'))
$output.SetAttributeValue('name', $name)
$output.SetAttributeValue('language', $Language)
foreach ($key in $previous.Keys) {
    if (!$entries.ContainsKey($key)) {
        Write-Host "Obsolete: $key"
    }
}
foreach ($key in $entries.Keys) {
    $entry = $entries[$key]
    if ($previous.ContainsKey($key) -and $previous[$key].Name -eq $entry.Name) {
        $entry = $previous[$key]
    }
    else {
        Write-Host "Needs translation: $key"
    }
    $copy = [System.Xml.Linq.XElement]::new($entry)
    $copy.SetAttributeValue('name', [string] $entries[$key].Attribute('name').Value)
    $output.Add($copy)
}

if ($Write -and $PSCmdlet.ShouldProcess($translationPath, 'Synchronize translation dictionary')) {
    $output.Save($translationPath)
}

$ErrorActionPreference = 'Stop'
$directory = [IO.Directory]::CreateTempSubdirectory('sasogine-translation-').FullName
$sync = Join-Path $PSScriptRoot 'Sync-Translation.ps1'

try {
    $template = Join-Path $directory 'editor.xdlt'
    $translation = Join-Path $directory 'editor.de.xdl'
    Set-Content -LiteralPath $template -Value @'
<dictionary name="Editor" language="en">
  <section name="Menu">
    <item name="menu.open">Open {0}</item>
    <asset name="menu.logo" source="file" assembly="Sample">logo.png</asset>
  </section>
</dictionary>
'@
    $original = @'
<dictionary name="Editor" language="de">
  <item name="menu.open">{0} öffnen</item>
  <item name="menu.old">Alt</item>
</dictionary>
'@
    Set-Content -LiteralPath $translation -Value $original -NoNewline
    & $sync -Template $template -Translation $translation -Language de
    if ((Get-Content -LiteralPath $translation -Raw) -cne $original) {
        throw 'Report mode changed the translation.'
    }

    & $sync -Template $template -Translation $translation -Language de -Write
    [xml] $result = Get-Content -LiteralPath $translation -Raw
    if ($result.dictionary.item.name -cne 'menu.open' -or
        $result.dictionary.item.InnerText -cne '{0} öffnen' -or
        $result.dictionary.asset.source -cne 'file' -or
        $result.dictionary.asset.assembly -cne 'Sample' -or
        $result.dictionary.asset.InnerText -cne 'logo.png') {
        throw 'Synchronization changed an existing translation, kept an obsolete entry, or lost resource metadata.'
    }

    $created = Join-Path $directory 'editor.fr.xdl'
    & $sync -Template $template -Translation $created -Language fr -Write
    [xml] $result = Get-Content -LiteralPath $created -Raw
    if ($result.dictionary.language -cne 'fr' -or $result.dictionary.item.InnerText -cne 'Open {0}') {
        throw 'Creating a translation did not preserve the template defaults.'
    }
    Write-Host 'Translation synchronization checks passed.'
}
finally {
    $resolved = (Resolve-Path -LiteralPath $directory).Path
    if ($resolved -eq $directory -and (Split-Path -Leaf $resolved) -like 'sasogine-translation-*') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}

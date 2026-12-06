param([string]$Mod = 'HamElinKit', [Parameter(Mandatory)][string]$File, [switch]$Update)
# Adds translations to every catalog in mods/<Mod>/src/i18n.
# -File is a UTF-8 JSON file that maps each Korean source string to its translations:
#   { "창 닫기": { "EN": "Close window", "JP": "ウィンドウを閉じる", ... } }
# Every catalog language must be present for every entry. An existing key keeps its translation
# unless -Update is given. Keep the entries file outside the repository or under work/.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$config = Get-ModConfig $Mod
$catalogs = @(Get-ChildItem -LiteralPath (Join-Path $config.Root 'src/i18n') -Filter *.json -File)
if (!$catalogs) { throw "mods/$Mod has no translation catalogs." }
$entries = Get-Content -Raw -LiteralPath $File -Encoding utf8 | ConvertFrom-Json -AsHashtable
if (!$entries -or $entries.Count -eq 0) { throw "No entries in $File." }
function ConvertTo-JsonText([string]$Text) {
    '"' + $Text.Replace('\', '\\').Replace('"', '\"').Replace("`r", '').Replace("`n", '\n').Replace("`t", '\t') + '"'
}
foreach ($key in $entries.Keys) {
    foreach ($catalog in $catalogs) {
        $value = $entries[$key][$catalog.BaseName]
        if ([string]::IsNullOrWhiteSpace($value)) { throw "Missing $($catalog.BaseName) translation for: $key" }
        $sourceArgs = [regex]::Matches($key, '\{\d+[^}]*\}').Value | Sort-Object
        $targetArgs = [regex]::Matches($value, '\{\d+[^}]*\}').Value | Sort-Object
        if (($sourceArgs -join '|') -cne ($targetArgs -join '|')) { throw "Placeholders differ ($($catalog.BaseName)): $key" }
    }
}
foreach ($catalog in $catalogs) {
    $bytes = [IO.File]::ReadAllBytes($catalog.FullName)
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [IO.File]::ReadAllText($catalog.FullName)
    $nl = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
    $added = [Collections.Generic.List[string]]::new()
    $updated = 0
    foreach ($key in $entries.Keys) {
        $line = ' ' + (ConvertTo-JsonText $key) + ': ' + (ConvertTo-JsonText $entries[$key][$catalog.BaseName]) + ','
        $pattern = '(?m)^\s*' + [regex]::Escape((ConvertTo-JsonText $key)) + '\s*:\s*"(?:[^"\\]|\\.)*"(,?)[ \t]*\r?$'
        $found = [regex]::Matches($text, $pattern)
        if ($found.Count -gt 1) { throw "$($catalog.Name) lists this key twice: $key" }
        if ($found.Count -eq 0) { $added.Add($line); continue }
        if (!$Update) { continue }
        $replacement = $line.TrimEnd(',') + $found[0].Groups[1].Value
        $text = $text.Remove($found[0].Index, $found[0].Length - ($found[0].Value.EndsWith("`r") ? 1 : 0)).Insert($found[0].Index, $replacement)
        $updated++
    }
    if ($added.Count) {
        $open = $text.IndexOf('{') + 1
        $text = $text.Substring(0, $open) + $nl + ($added -join $nl) + $nl + $text.Substring($open).TrimStart("`r", "`n")
    }
    if ($added.Count -or $updated) { [IO.File]::WriteAllText($catalog.FullName, $text, [Text.UTF8Encoding]::new($bom)) }
    Write-Output "$($catalog.BaseName)  added $($added.Count)  updated $updated"
}

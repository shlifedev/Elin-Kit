param(
    # Mod folder names. Default: every mod with steamworks/desc/.
    [string[]]$Mod,
    # With one mod: copy this language's description to the clipboard, ready to paste on the item page.
    [string]$Clip,
    # Write the English description into mods/<Mod>/package/package.xml.
    [switch]$UpdatePackage
)
# Converts the Workshop descriptions in mods/<Mod>/steamworks/desc/<language>.md to Steam BBCode in
# scripts/out/listing/<Mod>/<language>.txt, and lists each title, the size and the gallery images.
# Nothing is uploaded: paste the text on the item page. See scripts/docs/workshop-listing.md.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$repo = (Get-Item -LiteralPath "$PSScriptRoot/..").FullName
# pwsh -File passes "A,B" as one string.
$Mod = @($Mod | ForEach-Object { $_ -split '[,\s]+' } | Where-Object { $_ })
if (!$Mod) {
    $Mod = @(Get-ChildItem -LiteralPath "$repo/mods" -Directory |
        Where-Object { Test-Path -LiteralPath "$($_.FullName)/steamworks/desc" } | ForEach-Object Name)
}
if ($Clip -and $Mod.Count -ne 1) { throw '-Clip needs one mod: -Mod <Name> -Clip <language>.' }

function ConvertTo-Inline([string]$text) {
    $text = [regex]::Replace($text, '\*\*(.+?)\*\*', '[b]$1[/b]')
    $text = [regex]::Replace($text, '\[([^\]\[]+)\]\((https?://[^)\s]+)\)', '[url=$2]$1[/url]')
    $text -replace '`', ''
}

# A description file: "# title", then paragraphs, "## " and "### " headings, "- " lists, "---" and **bold**.
# A line that ends with a backslash keeps its line break in Markdown; Steam keeps every line break.
function ConvertTo-Listing([string]$path) {
    $lines = @(Get-Content -LiteralPath $path -Encoding utf8)
    if ($lines.Count -eq 0 -or $lines[0] -notmatch '^# (.+)$') { throw "$path must start with '# <title>'." }
    $title = $Matches[1].Trim()
    $out = [Collections.Generic.List[string]]::new()
    $inList = $false
    $swallow = $true    # drop blank lines here: after the title and after a rule
    foreach ($raw in $lines[1..($lines.Count - 1)]) {
        $line = ($raw.TrimEnd() -replace '\s*\\$', '')
        if ($line -match '^- (.+)$') {
            $item = $Matches[1]
            # A list sits directly under its heading.
            while ($out.Count -and $out[$out.Count - 1] -eq '' -and $out.Count -ge 2 -and $out[$out.Count - 2] -match '^\[h[23]\]') { $out.RemoveAt($out.Count - 1) }
            if (!$inList) { $out.Add('[list]'); $inList = $true }
            $out.Add('[*]' + (ConvertTo-Inline $item))
            $swallow = $false
            continue
        }
        if ($inList) { $out.Add('[/list]'); $inList = $false }
        if ($line -eq '') {
            if (!$swallow -and $out.Count -and $out[$out.Count - 1] -ne '') { $out.Add('') }
            continue
        }
        $swallow = $false
        if ($line -match '^### (.+)$') { $out.Add("[h3]$(ConvertTo-Inline $Matches[1])[/h3]") }
        elseif ($line -match '^## (.+)$') { $out.Add("[h2]$(ConvertTo-Inline $Matches[1])[/h2]") }
        elseif ($line -match '^#') { throw "${path}: only '## ' and '### ' headings are supported below the title: $line" }
        elseif ($line -match '^-{3,}$') { $out.Add('[hr][/hr]'); $swallow = $true }
        else { $out.Add((ConvertTo-Inline $line)) }
    }
    if ($inList) { $out.Add('[/list]') }
    while ($out.Count -and $out[$out.Count - 1] -eq '') { $out.RemoveAt($out.Count - 1) }
    [pscustomobject]@{ Title = $title; Description = ($out -join "`n") }
}

foreach ($name in $Mod) {
    $config = Get-ModConfig $name
    $folder = Join-Path $repo "mods/$name/steamworks"
    $target = Join-Path $repo "scripts/out/listing/$name"
    New-Item -ItemType Directory -Force $target | Out-Null
    Write-Output "$name  (Workshop item $($config.WorkshopItemId))"
    foreach ($file in Get-ChildItem -LiteralPath "$folder/desc" -Filter *.md | Sort-Object Name) {
        $listing = ConvertTo-Listing $file.FullName
        Set-Content -LiteralPath (Join-Path $target "$($file.BaseName).txt") -Value $listing.Description -Encoding utf8NoBOM
        # Steam limits: 128 characters for a title, 8,000 for a description.
        $flag = if ($listing.Description.Length -gt 8000 -or $listing.Title.Length -gt 128) { '  TOO LONG' } else { '' }
        Write-Output ('  {0,-10} {1,5} chars  {2}{3}' -f $file.BaseName, $listing.Description.Length, $listing.Title, $flag)
        if ($Clip -eq $file.BaseName) { Set-Clipboard -Value $listing.Description; Write-Output "             copied to the clipboard" }
        if ($file.BaseName -eq 'english') {
            $packagePath = Join-Path $repo "mods/$name/package/package.xml"
            $xml = Get-Content -LiteralPath $packagePath -Raw -Encoding utf8
            $pattern = '(?s)(<description>)(.*?)(</description>)'
            $current = [Net.WebUtility]::HtmlDecode([regex]::Match($xml, $pattern).Groups[2].Value)
            if (($current -replace '\s+', ' ').Trim() -ne ($listing.Description -replace '\s+', ' ').Trim()) {
                if ($UpdatePackage) {
                    $escaped = $listing.Description.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;')
                    if ($xml.Contains("`r`n")) { $escaped = $escaped.Replace("`n", "`r`n") }
                    $xml = [regex]::Replace($xml, $pattern, { param($m) $m.Groups[1].Value + $escaped + $m.Groups[3].Value })
                    Set-Content -LiteralPath $packagePath -Value $xml -NoNewline -Encoding utf8NoBOM
                    Write-Output '             package.xml description updated'
                } else {
                    Write-Warning "${name}: the description in package/package.xml differs from desc/english.md. Run with -UpdatePackage."
                }
            }
        }
    }
    if ($Clip -and !(Test-Path -LiteralPath "$folder/desc/$Clip.md")) { throw "mods/$name/steamworks/desc/$Clip.md does not exist." }
    # Steam refuses listing images of 2 MB or more.
    foreach ($image in Get-ChildItem -LiteralPath "$folder/images" -File -ErrorAction SilentlyContinue | Sort-Object Name) {
        Write-Output ('  {0,-24} {1,9:N0} bytes{2}' -f "images/$($image.Name)", $image.Length, $(if ($image.Length -ge 2MB) { '  TOO LARGE' } else { '' }))
    }
    Write-Output "  -> scripts/out/listing/$name/"
}

# Shared helpers for the build, install and QA scripts. Dot-source this file.
# Nothing here writes to the game folder.

function Get-RepoRoot { Split-Path $PSScriptRoot }

function Get-WorkshopPackageFiles { 'package.xml', 'preview.jpg', 'USAGE.md', 'flag-icons-LICENSE.txt' }

# The plugin version declared in src/Lab.cs.
function Get-PluginVersion {
    $source = [IO.File]::ReadAllText((Join-Path (Get-RepoRoot) 'src/Lab.cs'))
    $match = [regex]::Match($source, '\[BepInPlugin\("local\.elin\.devtools",\s*"Elin Kit",\s*"([0-9]+\.[0-9]+\.[0-9]+)"\)\]')
    if (!$match.Success) { throw 'BepInPlugin version not found in src/Lab.cs.' }
    $match.Groups[1].Value
}

# The newest CHANGELOG.md section as Steam BBCode, for the Workshop "Change Notes" tab.
# Sections start with "## <version> - <date>". Supported markup: "- " bullets, "### " subheadings,
# **bold** and `code`. The section version must match the plugin version.
function Get-ReleaseNotes {
    $path = Join-Path (Get-RepoRoot) 'CHANGELOG.md'
    if (!(Test-Path -LiteralPath $path)) { throw 'CHANGELOG.md is missing.' }
    $lines = [IO.File]::ReadAllText($path) -split '\r?\n'
    $start = -1
    for ($i = 0; $i -lt $lines.Length; $i++) { if ($lines[$i] -match '^## ') { $start = $i; break } }
    if ($start -lt 0) { throw 'CHANGELOG.md has no "## <version> - <date>" section.' }
    $head = [regex]::Match($lines[$start], '^## +([0-9]+\.[0-9]+\.[0-9]+) +- +([0-9]{4}-[0-9]{2}-[0-9]{2}) *$')
    if (!$head.Success) { throw "CHANGELOG.md section heading must read '## <version> - <yyyy-mm-dd>': $($lines[$start])" }
    $version = $head.Groups[1].Value
    $plugin = Get-PluginVersion
    if ($version -ne $plugin) { throw "The newest CHANGELOG.md section is $version but src/Lab.cs declares $plugin. Add release notes for $plugin." }
    $body = [Collections.Generic.List[string]]::new()
    $inList = $false
    for ($i = $start + 1; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match '^## ') { break }
        $text = $line.TrimEnd()
        # SteamCMD reads the note from a quoted VDF value.
        $text = $text.Replace('"', "'").Replace('\', '/')
        $text = [regex]::Replace($text, '\*\*(.+?)\*\*', '[b]$1[/b]')
        $text = [regex]::Replace($text, '`([^`]+)`', '$1')
        if ($text -match '^- +(.+)$') {
            if (!$inList) { $body.Add('[list]'); $inList = $true }
            $body.Add('[*]' + $Matches[1])
            continue
        }
        if ($inList -and $text -match '^ +(.+)$') { $body[$body.Count - 1] += ' ' + $Matches[1]; continue }
        if ($inList) { $body.Add('[/list]'); $inList = $false }
        if ($text -match '^### +(.+)$') { $body.Add('[b]' + $Matches[1] + '[/b]'); continue }
        if ($text -ne '' -or ($body.Count -gt 0 -and $body[$body.Count - 1] -ne '')) { $body.Add($text) }
    }
    if ($inList) { $body.Add('[/list]') }
    while ($body.Count -gt 0 -and $body[$body.Count - 1] -eq '') { $body.RemoveAt($body.Count - 1) }
    if ($body.Count -eq 0) { throw "CHANGELOG.md section $version is empty." }
    $bbcode = "[b]Elin Kit $version[/b]`n" + ($body -join "`n")
    # Steam limits Workshop text fields to 8000 characters; leave room for the build line.
    if ($bbcode.Length -gt 7500) { throw "Release notes for $version are $($bbcode.Length) characters. Keep them under 7500." }
    [pscustomobject]@{ Version = $version; Date = $head.Groups[2].Value; BBCode = $bbcode }
}

# Finds the Elin install. Order: explicit argument, ELIN_ROOT, elin.local.json, Steam libraries.
function Get-ElinRoot([string]$GameRoot) {
    $candidates = [System.Collections.Generic.List[string]]::new()
    if ($GameRoot) { $candidates.Add($GameRoot) }
    if ($env:ELIN_ROOT) { $candidates.Add($env:ELIN_ROOT) }
    $local = Join-Path (Get-RepoRoot) 'elin.local.json'
    if (Test-Path -LiteralPath $local) {
        $config = Get-Content -LiteralPath $local -Raw | ConvertFrom-Json
        if ($config.gameRoot) { $candidates.Add($config.gameRoot) }
    }
    foreach ($key in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam') {
        $steam = Get-ItemProperty -Path $key -ErrorAction SilentlyContinue
        $path = if ($steam.SteamPath) { $steam.SteamPath } else { $steam.InstallPath }
        if (!$path) { continue }
        $libraries = @($path)
        $vdf = Join-Path $path 'steamapps/libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            $libraries += [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"') |
                ForEach-Object { $_.Groups[1].Value -replace '\\\\', '\' }
        }
        foreach ($library in $libraries) { $candidates.Add((Join-Path $library 'steamapps/common/Elin')) }
    }
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath (Join-Path $candidate 'Elin_Data/Managed/Elin.dll'))) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }
    throw 'Elin installation not found. Set -GameRoot, ELIN_ROOT, or elin.local.json in the repository root ({"gameRoot":"..."}).'
}

function Get-Csc {
    $sdk = (& dotnet --list-sdks | Select-Object -Last 1)
    if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw '.NET SDK required. https://dotnet.microsoft.com/download' }
    $csc = Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
    if (!(Test-Path -LiteralPath $csc)) { throw "Could not find csc.dll at $csc" }
    return $csc
}

function Get-GameReferences([string]$Game) {
    @(Get-ChildItem "$Game/Elin_Data/Managed/*.dll") + @(Get-ChildItem "$Game/BepInEx/core/*.dll")
}

function Import-Cecil([string]$Game) {
    if (!('Mono.Cecil.ModuleDefinition' -as [type])) { Add-Type -Path (Join-Path $Game 'BepInEx/core/Mono.Cecil.dll') }
}

# Version facts of the installed game. The MVID of Elin.dll changes with every game build,
# so it is the fingerprint the mod compares at run time.
function Get-GameInfo([string]$Game) {
    $version = Get-Content -LiteralPath (Join-Path $Game 'version.json') -Raw | ConvertFrom-Json
    Import-Cecil $Game
    $module = [Mono.Cecil.ModuleDefinition]::ReadModule((Join-Path $Game 'Elin_Data/Managed/Elin.dll'))
    try { $mvid = $module.Mvid.ToString() } finally { $module.Dispose() }
    [pscustomobject]@{
        Version     = [string]$version.version
        VersionText = [string]$version.versionText
        Channel     = [string]$version.channel
        Unity       = [string]$version.unityVersion
        BuildDate   = [string]$version.buildDate
        Mvid        = $mvid
    }
}

function Get-AnalysisDir([string]$Version) {
    Join-Path $env:LOCALAPPDATA "ElinDevTools/analysis-$Version"
}

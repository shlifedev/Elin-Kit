# Shared helpers for the build, install and QA scripts. Dot-source this file.
# Nothing here writes to the game folder.

function Get-RepoRoot { Split-Path $PSScriptRoot }

function Get-WorkshopPackageFiles { 'package.xml', 'preview.jpg', 'USAGE.md', 'flag-icons-LICENSE.txt' }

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

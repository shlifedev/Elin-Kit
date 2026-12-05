param([string]$GameRoot, [string]$Decompiler = (Join-Path $env:LOCALAPPDATA 'ElinDevTools/ilspy/ilspycmd.exe'))
# Decompiles the installed game's managed assemblies into %LOCALAPPDATA%/ElinDevTools/analysis-<version>.
# The output is local reference material only: never copy it into this repository.
# Install the decompiler once with:
#   dotnet tool install ilspycmd --version 9.1.0 --tool-path "$env:LOCALAPPDATA\ElinDevTools\ilspy"
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$game = Get-ElinRoot $GameRoot
$info = Get-GameInfo $game
$outputDir = Get-AnalysisDir $info.Version
$managed = Join-Path $game 'Elin_Data/Managed'
if (!(Test-Path -LiteralPath $Decompiler)) { throw "ILSpy CLI was not found at $Decompiler. See the install command in the script header." }
$env:DOTNET_ROLL_FORWARD = 'Major'
New-Item -Force -ItemType Directory $outputDir | Out-Null
$assemblies = @(Get-ChildItem "$managed/*.dll")
foreach ($extra in 'Package/_ModdingKit/ElinModdingKit.dll', 'Package/Mod_Slot/Minigame.CustomSlots.dll') {
    $path = Join-Path $game $extra
    if (Test-Path -LiteralPath $path) { $assemblies += Get-Item -LiteralPath $path }
}
# assemblies.csv is the per-version fingerprint list. Diff two of them to see which assemblies changed.
$inventory = foreach ($dll in $assemblies) {
    $module = [Mono.Cecil.ModuleDefinition]::ReadModule($dll.FullName)
    try {
        $types = @($module.GetTypes()); $methods = @($types | ForEach-Object { $_.Methods } | Where-Object { $null -ne $_ })
        [pscustomobject]@{Assembly = $dll.Name; Types = $types.Count; Methods = $methods.Count; WithBody = @($methods | Where-Object HasBody).Count; Mvid = $module.Mvid; SHA256 = (Get-FileHash $dll.FullName).Hash }
    } finally { $module.Dispose() }
}
$inventory | Export-Csv "$outputDir/assemblies.csv" -NoTypeInformation -Encoding utf8
$assemblies | ForEach-Object -Parallel {
    $out = Join-Path $using:outputDir $_.BaseName
    $done = Join-Path $out 'decompile.log'
    if ((Test-Path $done) -and (Get-ChildItem -LiteralPath $out -Filter '*.csproj' | Select-Object -First 1) -and !(Select-String -LiteralPath $done -Pattern 'Unhandled exception|Exception:' -Quiet)) { return }
    New-Item -Force -ItemType Directory $out | Out-Null
    & $using:Decompiler -p -o $out -r $using:managed $_.FullName *> $done
    if ($LASTEXITCODE) { throw "Decompilation failed for $($_.Name). See $done." }
} -ThrottleLimit 3
Write-Output "Game version  $($info.VersionText) ($($info.Version))"
Write-Output "Analysis directory  $outputDir"

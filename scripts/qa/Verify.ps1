param([string]$SourceSlot, [string]$GameRoot, [string]$Dll,
      [ValidateSet('verified', 'interface')][string]$Suite = 'verified', [switch]$Keep)
# Integration check of the command layer and the save sandbox in an isolated player.
# 'verified' clones the save, creates and places items, saves and reloads, travels, restores the
# checkpoint and runs a scenario. 'interface' opens every page and catalog and crafts an item.
# Run in PowerShell 7 on Windows with Steam running. The source save is copied, never opened in place.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/QaCommon.ps1"
$game = Get-ElinRoot $GameRoot
$source = Resolve-SaveSlot $SourceSlot
$qa = New-QaPlayer $game $source $Dll 'qa'
Copy-Item "$PSScriptRoot/Steps/*.txt" -Destination $qa.Root
Add-QaFixture $game $qa.Player "$PSScriptRoot/Fixture.cs" 'ElinLab.Fixture'
$env:ELIN_LAB_FIXTURE = $qa.Root
$env:ELIN_LAB_TEST = $Suite
$env:SteamAppId = '2135150'
$env:SteamGameId = '2135150'
$proc = Start-Process -FilePath "$($qa.Player)/ElinLabPlayer.exe" -WorkingDirectory $qa.Player -WindowStyle Hidden -PassThru -ArgumentList "-screen-fullscreen 0 -screen-width 1260 -screen-height 800 -logFile `"$($qa.Root)/player.log`""
Write-Output "QA directory  $($qa.Root)"
Write-Output "QA DLL   $($qa.Dll)"
$finished = Wait-QaPlayer $proc 240
Remove-QaLinks $qa.Player
$env:ELIN_LAB_FIXTURE = $null; $env:ELIN_LAB_TEST = $null
$log = "$($qa.Root)/$Suite.log"
if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log }
$passed = $finished -and (Test-Path -LiteralPath $log) -and (Select-String -Quiet -LiteralPath $log -Pattern '  PASS$')
if (!$Keep) { Clear-QaRun $qa.Root }
if (!$finished) { throw "QA player timed out. See $($qa.Root)/player.log." }
if (!$passed) { throw 'QA failed' }

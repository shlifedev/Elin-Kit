param([Parameter(Mandatory = $true)][string]$Script,
      [string]$SourceSlot, [string]$GameRoot, [string]$Dll,
      [int]$Width = 1600, [int]$Height = 900, [int]$TimeoutSeconds = 420, [switch]$Keep)
# Captures the editor interface in an isolated player, one PNG per `shot|name` step.
# Script is a step file (see scripts/qa/scenarios and scripts/docs/qa.md). The window is shown off-screen so it
# renders without taking focus. The source save is copied, never opened in place.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/QaCommon.ps1"
$game = Get-ElinRoot $GameRoot
$source = Resolve-SaveSlot $SourceSlot
$qa = New-QaPlayer $game $source $Dll 'ui'
Copy-Item -LiteralPath (Resolve-Path -LiteralPath $Script).Path -Destination "$($qa.Root)/script.txt"
Add-QaFixture $game $qa.Player "$PSScriptRoot/UiFixture.cs" 'ElinLab.UiShots'
$env:ELIN_LAB_UISHOTS = $qa.Root
$env:SteamAppId = '2135150'
$env:SteamGameId = '2135150'
$proc = Start-Process -FilePath "$($qa.Player)/ElinLabPlayer.exe" -WorkingDirectory $qa.Player -WindowStyle Hidden -PassThru -ArgumentList "-screen-fullscreen 0 -screen-width $Width -screen-height $Height -logFile `"$($qa.Root)/player.log`""
Write-Output "검사 폴더  $($qa.Root)"
Write-Output "검사 DLL   $($qa.Dll)"
$finished = Wait-QaPlayer $proc $TimeoutSeconds -Render
Remove-QaLinks $qa.Player
$env:ELIN_LAB_UISHOTS = $null
$log = "$($qa.Root)/ui.log"
if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log }
$passed = $finished -and (Test-Path -LiteralPath $log) -and (Select-String -Quiet -LiteralPath $log -Pattern '  PASS$')
$errors = if (Test-Path -LiteralPath $log) { @(Select-String -LiteralPath $log -Pattern '=>  ERROR|=>  FAILED').Count } else { 0 }
if (!$Keep) { Clear-QaRun $qa.Root }
if (!$finished) { throw "검사 플레이어가 제한 시간 안에 끝나지 않았습니다. $($qa.Root)/player.log 참고" }
if (!$passed) { throw '검사 실패' }
Write-Output "단계 오류 ${errors}건 · 캡처 $(@(Get-ChildItem -LiteralPath $qa.Root -Filter *.png).Count)장 · $($qa.Root)"
if ($errors -gt 0) { exit 1 }

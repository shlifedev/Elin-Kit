param([string]$GameRoot, [string]$Dll, [switch]$PreviewOnly)
# Copies the built DLL and the package files into <game>/Package/ElinDevTools.
# The game maps the DLL while it runs, so a running game keeps its loaded copy:
# that copy is moved aside and the new build takes effect on the next launch.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$game = Get-ElinRoot $GameRoot
$repo = Get-RepoRoot
$target = Join-Path $game 'Package/ElinDevTools'
if ($PreviewOnly) {
    Copy-Item -LiteralPath (Join-Path $repo 'package/preview.jpg') -Destination (Join-Path $target 'preview.jpg') -Force
    return
}
if (!$Dll) { $Dll = Join-Path $repo 'scripts/out/ElinDevTools.dll' }
if (!(Test-Path -LiteralPath $Dll)) { throw "빌드 결과가 없습니다: $Dll  (먼저 scripts/Build.ps1)" }
New-Item -ItemType Directory -Force $target | Out-Null
$dest = Join-Path $target 'ElinDevTools.dll'
$running = [bool](Get-Process -Name Elin -ErrorAction SilentlyContinue)
try {
    Copy-Item -LiteralPath $Dll -Destination $dest -Force
} catch {
    $backup = Join-Path $env:LOCALAPPDATA 'ElinDevTools/backup'
    New-Item -ItemType Directory -Force $backup | Out-Null
    $aside = Join-Path $backup ("ElinDevTools-loaded-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.dll')
    [IO.File]::Move($dest, $aside)
    try { Copy-Item -LiteralPath $Dll -Destination $dest }
    catch { [IO.File]::Move($aside, $dest); throw }
    Write-Output "실행 중인 게임이 쓰던 DLL을 옮겼습니다: $aside"
}
# reserved-keys.txt is this PC's key reservation list. Keep an existing one and never overwrite it.
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $repo 'package') -File) {
    if ($file.Name -eq 'reserved-keys.txt' -and (Test-Path -LiteralPath (Join-Path $target $file.Name))) { continue }
    Copy-Item -LiteralPath $file.FullName -Destination $target -Force
}
Write-Output "설치 완료  $dest"
Write-Output ("SHA-256    " + (Get-FileHash -LiteralPath $dest).Hash)
if ($running) { Write-Output '게임이 실행 중입니다. 게임을 다시 켜야 새 빌드가 적용됩니다.' }

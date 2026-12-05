param([string]$GameRoot, [string]$Dll)
# Makes the folder and zip to hand to another player: dist/ElinDevTools and
# dist/ElinDevTools-<mod version>-for-<game version>.zip.
# reserved-keys.txt is left out on purpose: it lists the keys reserved on THIS PC.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$game = Get-ElinRoot $GameRoot
$repo = Get-RepoRoot
if (!$Dll) { $Dll = Join-Path $repo 'out/ElinDevTools.dll' }
if (!(Test-Path -LiteralPath $Dll)) { throw "빌드 결과가 없습니다: $Dll  (먼저 tools/Build.ps1)" }
$info = Get-GameInfo $game
$modVersion = ([xml](Get-Content -LiteralPath (Join-Path $repo 'package/package.xml') -Raw)).Meta.version
$dist = Join-Path $repo 'dist'
$folder = Join-Path $dist 'ElinDevTools'
if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
New-Item -ItemType Directory -Force $folder | Out-Null
Copy-Item -LiteralPath $Dll -Destination $folder
Get-ChildItem -LiteralPath (Join-Path $repo 'package') -File | Where-Object Name -ne 'reserved-keys.txt' |
    ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $folder }
$zip = Join-Path $dist "ElinDevTools-$modVersion-for-$($info.Version).zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path $folder -DestinationPath $zip
Write-Output "배포 폴더  $folder"
Write-Output "압축 파일  $zip"
Write-Output "받는 사람은 압축을 풀어 ElinDevTools 폴더를 엘린 설치 폴더의 Package 안에 넣으면 됩니다. 게임 버전 $($info.VersionText) 기준입니다."

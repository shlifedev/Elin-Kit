param([string]$GameRoot, [string]$Dll)
# Build a Workshop content folder and a separate zip for manual installation.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$game = Get-ElinRoot $GameRoot
$repo = Get-RepoRoot
$out = Join-Path $PSScriptRoot 'out'
$dist = Join-Path $repo 'dist'
New-Item -ItemType Directory -Force $out, $dist | Out-Null
$stage = Join-Path $out ("pack-" + [guid]::NewGuid().ToString('N'))
$payload = Join-Path $stage 'ElinDevTools'
$folder = Join-Path $dist 'ElinDevTools'
$previous = Join-Path $stage 'previous'
$published = $false

# Serialize replacements and keep the last complete package if preparation fails.
$lock = [IO.File]::Open((Join-Path $out 'pack.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
try {
    New-Item -ItemType Directory -Path $payload -Force | Out-Null
    $binary = Join-Path $payload 'ElinDevTools.dll'
    if ($Dll) {
        Copy-Item -LiteralPath $Dll -Destination $binary
    } else {
        & "$PSScriptRoot/Build.ps1" -GameRoot $game -OutputPath $binary
    }
    & "$PSScriptRoot/ApiCheck.ps1" -GameRoot $game -Dll $binary
    if ($LASTEXITCODE) { throw '호환 검사에 실패해 배포 생성을 중단했습니다.' }

    foreach ($name in 'package.xml', 'preview.jpg', 'USAGE.md', 'flag-icons-LICENSE.txt') {
        Copy-Item -LiteralPath (Join-Path $repo "package/$name") -Destination $payload
    }
    $modVersion = ([xml](Get-Content -LiteralPath "$payload/package.xml" -Raw)).Meta.version
    $gameVersion = (Get-GameInfo $game).Version
    $zip = Join-Path $out "ElinDevTools-$modVersion-for-$gameVersion.zip"
    $archive = Join-Path $stage 'package.zip'
    Compress-Archive -LiteralPath $payload -DestinationPath $archive

    if (Test-Path -LiteralPath $folder) { [IO.Directory]::Move($folder, $previous) }
    try {
        [IO.Directory]::Move($payload, $folder)
        try { [IO.File]::Move($archive, $zip, $true) }
        catch {
            [IO.Directory]::Move($folder, $payload)
            throw
        }
    } catch {
        if (Test-Path -LiteralPath $previous) { [IO.Directory]::Move($previous, $folder) }
        throw
    }
    $published = $true
    Write-Output "창작마당 콘텐츠 폴더  $folder"
    Write-Output "수동 설치용 ZIP       $zip"
} finally {
    $lock.Dispose()
    if ((Test-Path -LiteralPath $stage) -and ($published -or !(Test-Path -LiteralPath $previous))) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

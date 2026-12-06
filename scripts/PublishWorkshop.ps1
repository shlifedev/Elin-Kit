param(
    [Parameter(Mandatory)][string]$SteamCmd,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_.@-]*$')][string]$Account,
    [Parameter(Mandatory)][ValidatePattern('^[1-9][0-9]*$')][string]$ItemId,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{40}$')][string]$Revision
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$client = (Get-Item -LiteralPath $SteamCmd).FullName
$folder = (Get-Item -LiteralPath "$PSScriptRoot/../dist/ElinDevTools").FullName.Replace('\', '/')
[uint64]$number = 0
if (![uint64]::TryParse($ItemId, [ref]$number)) { throw 'Invalid Steam Workshop item ID.' }

# Pack.ps1 creates this directory from scratch. Never publish a checkout or a local game installation.
$expected = @('ElinDevTools.dll') + @(Get-WorkshopPackageFiles)
$files = @(Get-ChildItem -LiteralPath $folder -Force)
if ((Compare-Object $expected @($files.Name)) -or
    ($files | Where-Object { $_.PSIsContainer -or $_.Length -eq 0 -or $_.LinkType })) {
    throw 'Unexpected Workshop payload. Run scripts/Pack.ps1 before publishing.'
}

# The newest CHANGELOG.md section becomes the entry on the item's Change Notes tab.
$notes = Get-ReleaseNotes
$changeNote = $notes.BBCode + "`n`nBuild " + $Revision.Substring(0, 7)

# Omitted Workshop fields retain their current values, including visibility and Elin's ID tag.
$manifest = Join-Path ([IO.Path]::GetTempPath()) ("elin-workshop-" + [guid]::NewGuid().ToString('N') + '.vdf')
try {
    @"
"workshopitem"
{
    "appid"           "2135150"
    "publishedfileid" "$ItemId"
    "contentfolder"   "$folder"
    "changenote"      "$changeNote"
}
"@ | Set-Content -LiteralPath $manifest -Encoding utf8NoBOM

    Push-Location -LiteralPath (Split-Path $client)
    try {
        $output = & $client +@ShutdownOnFailedCommand 1 +@NoPromptForPassword 1 +login $Account +workshop_build_item $manifest +quit 2>&1 | Out-String
        $code = $LASTEXITCODE
    } finally { Pop-Location }
    if ($code -ne 0 -or $output -match '(?im)^\s*ERROR!' -or $output -notmatch '(?im)^\s*Success\.(?:\s|$)') {
        # Steam's logs may contain account details and signed URLs. Report only known stage names.
        $progress = [regex]::Matches($output, 'Preparing update|Preparing content|Uploading content|Uploading preview image|Committing update').Value
        if ($progress) { Write-Output ("SteamCMD progress: " + (($progress | Select-Object -Unique) -join ', ')) }
        $steamRoot = Split-Path $client
        $stages = 'Upload starting for workshop item|Failed to initialize depotID \d+ build|Building file listing|Uploading new manifest|Success! New manifestID|Uploaded new content|Reverting to previous content|Upload finished for workshop item'
        foreach ($log in 'workshopbuilds/depot_build_2135150.log', 'logs/workshop_log.txt') {
            $path = Join-Path $steamRoot $log
            if (Test-Path -LiteralPath $path) {
                $events = Select-String -LiteralPath $path -Pattern $stages -AllMatches
                foreach ($stage in ($events.Matches.Value | Select-Object -Unique)) {
                    if ($stage) { Write-Output "Steam ($log): $stage" }
                }
            }
        }
        $reason = [regex]::Match($output, '(?im)ERROR! Failed to update workshop item \(([A-Za-z0-9 _-]+)\)').Groups[1].Value
        throw "SteamCMD did not confirm the Workshop update (exit $code). $reason"
    }
    Write-Output "Updated Workshop item $ItemId to $Revision with the $($notes.Version) change note."
} finally {
    if (Test-Path -LiteralPath $manifest) { Remove-Item -LiteralPath $manifest -Force }
}

param([Parameter(Mandatory)][string]$SteamCmd, [string[]]$Branch = @('public', 'nightly'))
# Prints Elin's current Steam build ID for each branch. The app info is public, so SteamCMD logs in
# anonymously and no Steam account is needed. Writes nothing outside SteamCMD's own folder.
# The CI workflow .github/workflows/elin-update.yml uses it to notice game updates.
$ErrorActionPreference = 'Stop'
$client = (Get-Item -LiteralPath $SteamCmd).FullName
Push-Location -LiteralPath (Split-Path $client)
try {
    $output = & $client +@ShutdownOnFailedCommand 1 +@NoPromptForPassword 1 +login anonymous +app_info_update 1 +app_info_print 2135150 +quit 2>&1 | Out-String
    $code = $LASTEXITCODE
} finally { Pop-Location }

# app_info_print writes the app info as VDF text. depots/branches holds one block per branch:
#   "public" { "buildid" "26882702" "timeupdated" "1795486046" ... }
$start = $output.IndexOf('"branches"')
$open = if ($start -ge 0) { $output.IndexOf('{', $start) } else { -1 }
if ($open -lt 0) { throw "SteamCMD printed no branch list for Elin (exit $code). Output ended with: $($output.Substring([Math]::Max(0, $output.Length - 400)))" }
$depth = 0
$close = -1
for ($i = $open; $i -lt $output.Length; $i++) {
    if ($output[$i] -eq '{') { $depth++ }
    elseif ($output[$i] -eq '}') { $depth--; if ($depth -eq 0) { $close = $i; break } }
}
if ($close -lt 0) { throw 'The branch list in the SteamCMD output is cut off.' }
$blocks = @{}
foreach ($match in [regex]::Matches($output.Substring($open + 1, $close - $open - 1), '"([^"]+)"\s*\{([^{}]*)\}')) {
    $blocks[$match.Groups[1].Value] = $match.Groups[2].Value
}
foreach ($name in $Branch) {
    if (!$blocks.ContainsKey($name)) { throw "Elin has no Steam branch named '$name'. Branches: $($blocks.Keys -join ', ')" }
    $body = $blocks[$name]
    if ($body -notmatch '"buildid"\s+"([0-9]+)"') { throw "The '$name' branch has no build ID." }
    $buildId = $Matches[1]
    $updated = if ($body -match '"timeupdated"\s+"([0-9]+)"') { [DateTimeOffset]::FromUnixTimeSeconds([long]$Matches[1]).UtcDateTime } else { $null }
    [pscustomobject]@{ Branch = $name; BuildId = $buildId; Updated = $updated }
}

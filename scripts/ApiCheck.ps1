param([string]$Mod = 'HamElinKit', [string]$GameRoot, [string]$Dll, [switch]$Quiet)
# Checks a mod's built DLL against the game that is installed right now.
#  1. Every type, method and field the DLL references must still resolve in the game's assemblies.
#  2. Every entry in mods/<Mod>/touchpoints.json (Harmony targets and other names the compiler cannot see) must exist.
# Use it after a game update with the PREVIOUS build of the DLL to get the list of what broke
# before touching any code. Exit code 0 means nothing is missing.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$game = Get-ElinRoot $GameRoot
$repo = Get-RepoRoot
$config = Get-ModConfig $Mod
if (!$Dll) { $Dll = Join-Path $repo "scripts/out/$($config.Assembly).dll" }
if (!(Test-Path -LiteralPath $Dll)) { throw "DLL to check was not found: $Dll" }
Import-Cecil $game
$managed = Join-Path $game 'Elin_Data/Managed'
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
$resolver.AddSearchDirectory((Join-Path $game 'BepInEx/core'))
$parameters = [Mono.Cecil.ReaderParameters]::new()
$parameters.AssemblyResolver = $resolver
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($Dll, $parameters)
$problems = [System.Collections.Generic.List[object]]::new()
try {
    $self = $module.Assembly.Name.Name
    # 1. compiled references
    $missing = @{}
    foreach ($reference in $module.GetTypeReferences()) {
        if ($reference.Scope.Name -eq $self) { continue }
        $definition = $null
        try { $definition = $reference.Resolve() } catch { }
        if (!$definition) { $missing[$reference.FullName] = 'type' }
    }
    foreach ($reference in $module.GetMemberReferences()) {
        # Array accessors (Get/Set/Address on T[,]) are supplied by the runtime and have no definition.
        if ($reference.DeclaringType -is [Mono.Cecil.ArrayType]) { continue }
        $definition = $null
        try { $definition = $reference.Resolve() } catch { }
        if (!$definition) { $missing[$reference.FullName] = if ($reference -is [Mono.Cecil.FieldReference]) { 'field' } else { 'method' } }
    }
    if ($missing.Count -gt 0) {
        # Name the places in our source that use each missing member.
        $users = @{}
        foreach ($type in $module.GetTypes()) {
            foreach ($method in $type.Methods) {
                if (!$method.HasBody) { continue }
                foreach ($instruction in $method.Body.Instructions) {
                    $operand = $instruction.Operand
                    if ($operand -is [Mono.Cecil.MemberReference] -and $missing.ContainsKey($operand.FullName)) {
                        if (!$users.ContainsKey($operand.FullName)) { $users[$operand.FullName] = [System.Collections.Generic.HashSet[string]]::new() }
                        [void]$users[$operand.FullName].Add(($method.DeclaringType.Name + '.' + $method.Name))
                    }
                }
            }
        }
        foreach ($name in ($missing.Keys | Sort-Object)) {
            $problems.Add([pscustomobject]@{ Source = 'compiled'; Kind = $missing[$name]; Target = $name; UsedIn = (@($users[$name]) -join ', ') })
        }
    }
    $referenceCount = @($module.GetTypeReferences()).Count + @($module.GetMemberReferences()).Count

    # 2. names the compiler cannot check
    # A mod without Harmony targets or reflected names has no touchpoints.json.
    $touchFile = Join-Path $config.Root 'touchpoints.json'
    $touchpoints = if (Test-Path -LiteralPath $touchFile) { Get-Content -LiteralPath $touchFile -Raw | ConvertFrom-Json } else { [pscustomobject]@{ entries = @() } }
    $loaded = @{}
    foreach ($entry in $touchpoints.entries) {
        $assemblyPath = Join-Path $managed ($entry.assembly + '.dll')
        if (!$loaded.ContainsKey($entry.assembly)) {
            $loaded[$entry.assembly] = if (Test-Path -LiteralPath $assemblyPath) { [Mono.Cecil.ModuleDefinition]::ReadModule($assemblyPath, $parameters) } else { $null }
        }
        $gameModule = $loaded[$entry.assembly]
        $where = "$($entry.type)" + $(if ($entry.member) { ".$($entry.member)" } else { '' })
        if (!$gameModule) { $problems.Add([pscustomobject]@{ Source = 'touchpoint'; Kind = 'assembly'; Target = $entry.assembly; UsedIn = $entry.usedIn }); continue }
        $type = $gameModule.GetTypes() | Where-Object { $_.FullName -eq $entry.type } | Select-Object -First 1
        if (!$type) { $problems.Add([pscustomobject]@{ Source = 'touchpoint'; Kind = 'type'; Target = $where; UsedIn = $entry.usedIn }); continue }
        if (!$entry.member) { continue }
        $found = $null; $owner = $null
        # Walk the base types: Harmony's AccessTools.Method also finds inherited members.
        for ($current = $type; $current -and !$found; ) {
            switch ($entry.kind) {
                'method'   { $found = $current.Methods | Where-Object { $_.Name -eq $entry.member } | Select-Object -First 1 }
                'field'    { $found = $current.Fields | Where-Object { $_.Name -eq $entry.member } | Select-Object -First 1 }
                'property' { $found = $current.Properties | Where-Object { $_.Name -eq $entry.member } | Select-Object -First 1 }
            }
            if ($found) { $owner = $current }
            $base = $current.BaseType
            $current = $null
            if (!$found -and $base) { try { $current = $base.Resolve() } catch { } }
        }
        if (!$found) { $problems.Add([pscustomobject]@{ Source = 'touchpoint'; Kind = $entry.kind; Target = $where; UsedIn = $entry.usedIn }); continue }
        if ($entry.kind -eq 'method' -and $entry.unique) {
            # The source finds this method by name alone; a second overload makes that lookup ambiguous.
            $overloads = @($owner.Methods | Where-Object { $_.Name -eq $entry.member }).Count
            if ($overloads -gt 1) { $problems.Add([pscustomobject]@{ Source = 'touchpoint'; Kind = 'overload'; Target = "$where has $overloads overloads"; UsedIn = $entry.usedIn }) }
        }
        if ($entry.kind -eq 'method' -and $entry.params) {
            # Harmony binds patch arguments by parameter NAME, so a rename breaks the patch.
            $names = @($found.Parameters | ForEach-Object Name)
            foreach ($need in $entry.params) {
                if ($names -notcontains $need) {
                    $problems.Add([pscustomobject]@{ Source = 'touchpoint'; Kind = 'parameter'; Target = "$where($($names -join ', ')) is missing '$need'"; UsedIn = $entry.usedIn })
                }
            }
        }
    }
    $touchCount = @($touchpoints.entries).Count
} finally {
    $module.Dispose()
    foreach ($m in $loaded.Values) { if ($m) { $m.Dispose() } }
}
$info = Get-GameInfo $game
Write-Output "Game        $($info.VersionText) ($($info.Version))  Elin.dll MVID $($info.Mvid)"
Write-Output "Checked DLL  $Dll"
Write-Output "Checked $referenceCount compiled references and $touchCount named targets"
if ($problems.Count -eq 0) { Write-Output 'Result      No issues'; exit 0 }
Write-Output "Result      $($problems.Count) issues"
if (!$Quiet) { $problems | Sort-Object Source, Target | Format-Table Source, Kind, Target, UsedIn -AutoSize -Wrap | Out-String -Width 220 | Write-Output }
exit 1

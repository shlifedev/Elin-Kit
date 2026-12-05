# Korean literals are also used by old scenario files. Verify their translations at build time.
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.CSharp.dll')
$keys = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($file in Get-ChildItem "$repo/src/*.cs") {
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName))
    foreach ($token in $tree.GetRoot().DescendantTokens()) {
        if ($token.RawKind -eq [int][Microsoft.CodeAnalysis.CSharp.SyntaxKind]::StringLiteralToken -and $token.ValueText -match '[가-힣]') {
            [void]$keys.Add($token.ValueText)
        }
    }
}
$english = Get-Content -Raw -LiteralPath "$repo/src/i18n/EN.json" | ConvertFrom-Json -AsHashtable
foreach ($key in $keys) { if (!$english.ContainsKey($key)) { throw "Missing EN translation: $key" } }
foreach ($code in 'EN','JP','CN','ZHTW','DE','ES','FR','PTBR','RU','TR','VN') {
    $table = Get-Content -Raw -LiteralPath "$repo/src/i18n/$code.json" | ConvertFrom-Json -AsHashtable
    if ($table.Count -ne $english.Count) { throw "Wrong catalog size: $code" }
    foreach ($key in $english.Keys) {
        $target = $table[$key]
        if ([string]::IsNullOrWhiteSpace($target)) { throw "Missing translation ($code): $key" }
        if ($key.Contains('{')) {
            $sourceArgs = [regex]::Matches($key, '\{\d+[^}]*\}').Value | Sort-Object
            $targetArgs = [regex]::Matches($target, '\{\d+[^}]*\}').Value | Sort-Object
            if (($sourceArgs -join '|') -cne ($targetArgs -join '|')) { throw "Changed placeholders ($code): $key" }
        }
    }
}
Write-Output "Elin Kit · 12 locales · $($english.Count) catalog entries"

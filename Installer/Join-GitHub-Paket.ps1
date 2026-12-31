param([string]$Parts = $PSScriptRoot, [string]$Output = (Join-Path $PSScriptRoot 'RogueTraderGermanTTS_1.0.0_GitHub.zip'))
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Output) { throw 'Die Zieldatei existiert bereits.' }
$manifest = Get-Content -LiteralPath (Join-Path $Parts 'GitHub-Teile.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($entry in $manifest) {
    $file = Join-Path $Parts $entry.name
    if ((Get-Item -LiteralPath $file).Length -ne $entry.bytes -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.sha256) {
        throw "Teil fehlerhaft: $($entry.name)"
    }
}
$dest = [IO.File]::Open($Output, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try {
    foreach ($entry in $manifest) {
        $src = [IO.File]::OpenRead((Join-Path $Parts $entry.name))
        try { $src.CopyTo($dest, 4MB) } finally { $src.Dispose() }
    }
} finally { $dest.Dispose() }
Write-Output "ZIP erstellt: $Output"

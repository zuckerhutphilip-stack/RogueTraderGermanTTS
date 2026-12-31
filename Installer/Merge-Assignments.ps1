param([string]$ModPath = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$tts = Join-Path $ModPath 'TTS'
$current = Join-Path $tts 'Charakterstimmen.json'
$defaults = Join-Path $tts 'Charakterstimmen.1.0.0.json'
$new = Get-Content -LiteralPath $defaults -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not (Test-Path -LiteralPath $current)) {
    Copy-Item -LiteralPath $defaults -Destination $current
    exit 0
}
$backupDir = Join-Path $env:LOCALAPPDATA 'RogueTraderGermanTTS\Backups'
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
$backup = Join-Path $backupDir ('Charakterstimmen-' + [Guid]::NewGuid().ToString('N') + '.json')
Copy-Item -LiteralPath $current -Destination $backup
$old = Get-Content -LiteralPath $current -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($property in $new.PSObject.Properties) {
    $old | Add-Member -NotePropertyName $property.Name -NotePropertyValue $property.Value -Force
}
$temp = $current + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
$replaceBackup = $temp + '.old'
try {
    [IO.File]::WriteAllText($temp, ($old | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding($false)))
    [IO.File]::Replace($temp, $current, $replaceBackup)
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
    if ((Test-Path -LiteralPath $replaceBackup) -and (Test-Path -LiteralPath $backup)) {
        Remove-Item -LiteralPath $replaceBackup
    }
}
Write-Output "Stimmenzuordnung aktualisiert. Sicherung: $backup"

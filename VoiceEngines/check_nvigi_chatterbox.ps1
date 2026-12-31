param([string]$PackRoot)
$ErrorActionPreference='Stop'
$free=(Get-PSDrive C).Free
Write-Output ("Freier Speicher C: {0:N2} GiB" -f ($free / 1GB))
Write-Output ("Oberhalb der 10-GiB-Reserve: {0:N2} GiB" -f ([Math]::Max(0, $free-10GB) / 1GB))
if(Get-Command nvidia-smi -ErrorAction SilentlyContinue){
    & nvidia-smi --query-gpu=name,driver_version,memory.total,memory.free --format=csv,noheader,nounits
}
if(!$PackRoot){
    Write-Output 'Kein lokales NVIGI-Paket angegeben. Prüfung der Laufzeit und Modelle ausstehend.'
    exit 2
}
$root=(Resolve-Path -LiteralPath $PackRoot).Path
$files=@(Get-ChildItem -LiteralPath $root -Recurse -File)
$required=@('nvigi.tts.chatterbox.exe','nvigi.core.framework.dll','nvigi.plugin.hwi.common.dll')
$missing=@($required | Where-Object {$_ -notin $files.Name})
$plugins=@($files | Where-Object {$_.Name -match '^nvigi\.plugin\.tts\.chatterbox(-ggml)?\.(cuda|vk|d3d12)\.dll$'})
$models=@($files | Where-Object {$_.Name -eq 'multilingual_chatterbox_llama_backbone_tts_q4_0.gguf'})
$voices=@($files | Where-Object {$_.Name -eq 'german.json' -and $_.FullName -match 'spk_emb'})
if($missing.Count -or !$plugins.Count -or !$models.Count -or !$voices.Count){
    Write-Output "Unvollständiges Paket. Fehlende Grunddateien: $($missing -join ', ')"
    Write-Output "Plugins: $($plugins.Count), Multilingual-Modell: $($models.Count), deutsche Sprecherdatei: $($voices.Count)"
    exit 3
}
Write-Output 'Grunddateien gefunden. Versionsgleichheit, weitere Abhängigkeiten und Nutzungsrechte sind gesondert zu prüfen.'
Write-Output "CLI: $((($files | Where-Object Name -eq 'nvigi.tts.chatterbox.exe').FullName) -join ', ')"
Write-Output "Modelle: $(($models.FullName) -join ', ')"
Write-Output "Sprecher: $(($voices.FullName) -join ', ')"

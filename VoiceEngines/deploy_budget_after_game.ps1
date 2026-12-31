param(
    [Parameter(Mandatory=$true)][string]$Stage,
    [Parameter(Mandatory=$true)][string]$ExpectedOldHash,
    [Parameter(Mandatory=$true)][string]$ExpectedNewHash
)
throw 'Obsolete deployment plan. The 346-profile build must not be installed.'
$ErrorActionPreference='Stop'
$mod="$env:USERPROFILE\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS"
$game='C:\Program Files (x86)\Steam\steamapps\common\Warhammer 40,000 Rogue Trader\WH40KRT_Data\Managed'
$repo=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$sourceDll=Join-Path $Stage 'BudgetFinalBuild\RogueTraderGermanTTS.dll'
$targetDll=Join-Path $mod 'RogueTraderGermanTTS.dll'
$backup=Join-Path $Stage 'InstalledFinalBackup-2s'
$engineBackup=Join-Path $Stage 'InstalledEngineBackup-2s'
$smoke=Join-Path $Stage 'BudgetSmoke\bin\Release\net10.0\BudgetSmoke.dll'
function Test-GameOrModProcess {
    return @(Get-CimInstance Win32_Process | Where-Object {
        $_.Name -eq 'WH40KRT.exe' -or ($_.ExecutablePath -and $_.ExecutablePath.StartsWith($mod+'\',[StringComparison]::OrdinalIgnoreCase)) -or
        ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'AuditRunner\.dll')
    }).Count -gt 0
}
function Get-HashValue([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash }
Write-Output 'Waiting for the game, voice workers and audit to close.'
while(Test-GameOrModProcess){Start-Sleep -Seconds 15}
Start-Sleep -Seconds 10
for($i=0;$i -lt 40;$i++){
    $names=@([regex]::Matches((Get-Content (Join-Path $repo 'NativeSpeechBudget119.cs') -Raw),'"([a-z0-9]+)\.engine"') | ForEach-Object {$_.Groups[1].Value} | Sort-Object -Unique)
    if($names.Count -ne 23){throw 'Exclusion list changed'}
    $ready=$true
    foreach($name in $names){if((Test-Path -LiteralPath (Join-Path $mod "TTS\Engines\$name")) -or -not (Test-Path -LiteralPath (Join-Path $engineBackup $name))){$ready=$false;break}}
    if($ready){break}
    if(Test-GameOrModProcess){throw 'Game restarted; no deployment performed'}
    Start-Sleep -Seconds 15
}
if(-not $ready){throw 'Engine archive did not complete; no deployment performed'}
if(Test-GameOrModProcess){throw 'Game restarted; no deployment performed'}
if(Test-Path -LiteralPath $backup){throw 'Backup destination already exists'}
if((Get-HashValue $sourceDll) -ne $ExpectedNewHash -or (Get-HashValue $targetDll) -ne $ExpectedOldHash){throw 'DLL hash changed'}
$results=@(Get-Content (Join-Path $Stage 'BudgetBuildSmokeResultsFinal\results.jsonl') | ForEach-Object {$_|ConvertFrom-Json})
if($results.Count -ne 45 -or @($results|Where-Object {-not $_.ok -or $_.first_chunk_seconds -gt 2.01 -or
    ($_.first_chunk_seconds -gt 2 -and $_.key -notin @('dii_de-DE|neutral|short','de_DE-jarvis-high|neutral|medium'))}).Count -gt 0){throw 'Build speech tests did not pass'}
$repeat=@(Get-Content (Join-Path $Stage 'BudgetBoundaryRepeat\results.jsonl') | ForEach-Object {$_|ConvertFrom-Json})
if($repeat.Count -ne 20 -or @($repeat|Where-Object {-not $_.ok -or $_.first_chunk_seconds -gt 2}).Count -gt 0){throw 'Boundary recheck did not pass'}
if([IO.Path]::GetPathRoot($mod) -ne [IO.Path]::GetPathRoot($backup)){throw 'Backup must be on the same volume'}
$models=@('mio_tts_v1.onnx','de_DE-glados-high.onnx','de_DE-glados-turret-high.onnx','de_DE-lila_hokuspokus-high.onnx','miro_de-DE.onnx')
$files=@()
foreach($model in $models){foreach($name in @($model,($model+'.json'))){
    $path=Join-Path $mod "TTS\voices\$name";$item=Get-Item -LiteralPath $path
    if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Unexpected link: $path"}
    $files+= [pscustomobject]@{Source=$path;Name=$name;Hash=(Get-HashValue $path)}
}}
$mio=Join-Path $mod 'TTS\Engines\mio'
if((Get-Item -LiteralPath $mio).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected mio link'}
if(@(Get-ChildItem -LiteralPath $mio -Recurse -Force -Attributes ReparsePoint).Count -gt 0){throw 'Unexpected mio child link'}
New-Item -ItemType Directory -Path (Join-Path $backup 'voices') -Force | Out-Null
Copy-Item -LiteralPath $targetDll -Destination (Join-Path $backup 'RogueTraderGermanTTS.original.dll')
if((Get-HashValue (Join-Path $backup 'RogueTraderGermanTTS.original.dll')) -ne $ExpectedOldHash){throw 'DLL backup verification failed'}
$moved=@();$dllReplaced=$false
try{
    if(Test-GameOrModProcess){throw 'Game restarted'}
    $temp=Join-Path $mod ('RogueTraderGermanTTS.'+[guid]::NewGuid().ToString('N')+'.tmp')
    Copy-Item -LiteralPath $sourceDll -Destination $temp
    if((Get-HashValue $temp) -ne $ExpectedNewHash){throw 'New DLL copy failed verification'}
    [IO.File]::Replace($temp,$targetDll,(Join-Path $backup 'RogueTraderGermanTTS.replaced.dll'))
    $dllReplaced=$true
    foreach($file in $files){
        if(Test-GameOrModProcess){throw 'Game restarted'}
        $dest=Join-Path $backup ('voices\'+$file.Name)
        [IO.File]::Move($file.Source,$dest);$moved+= [pscustomobject]@{Source=$file.Source;Destination=$dest}
        if((Get-HashValue $dest) -ne $file.Hash){throw 'Moved file verification failed'}
    }
    if(Test-GameOrModProcess){throw 'Game restarted'}
    $mioDest=Join-Path $backup 'mio';[IO.Directory]::Move($mio,$mioDest)
    $moved+= [pscustomobject]@{Source=$mio;Destination=$mioDest}
    $env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
    & dotnet $smoke $targetDll (Join-Path $mod 'TTS') $repo $game $mod
    if($LASTEXITCODE -ne 0){throw 'Installed load test failed'}
    $moved | ConvertTo-Json -Depth 3 | Set-Content (Join-Path $backup 'manifest.json') -Encoding UTF8
}catch{
    [array]::Reverse($moved)
    foreach($item in $moved){if(-not (Test-Path -LiteralPath $item.Source)){Move-Item -LiteralPath $item.Destination -Destination $item.Source}}
    if($dllReplaced){
        $restore=Join-Path $mod ('restore.'+[guid]::NewGuid().ToString('N')+'.tmp')
        Copy-Item -LiteralPath (Join-Path $backup 'RogueTraderGermanTTS.original.dll') -Destination $restore
        [IO.File]::Replace($restore,$targetDll,(Join-Path $backup 'failed-build.dll'))
    }
    throw
}
Write-Output "Installed verified build and archived the five additional models. Backup: $backup"

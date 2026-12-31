param([Parameter(Mandatory=$true)][string]$Stage)
$ErrorActionPreference='Stop'
$build=Join-Path $Stage 'ModBuild'
$backup=Join-Path $Stage 'LatencySourceBackup'
if(Test-Path -LiteralPath $backup){throw 'Latency test already staged'}
New-Item -ItemType Directory -Path $backup | Out-Null
foreach($name in @('NativeVoiceWorker.cs','NativeTtsService.cs')){
    Copy-Item -LiteralPath (Join-Path $build $name) -Destination $backup
}
$worker=Join-Path $build 'NativeVoiceWorker.cs'
$s=Get-Content -LiteralPath $worker -Raw
$markers=@('private bool StreamsAudio => IsCuda || IsParlerCuda;',
           'string key=Path.GetFileNameWithoutExtension(model);',
           'chunkSize=key=="bark"?20:')
foreach($m in $markers){if(-not $s.Contains($m)){throw "Missing worker marker $m"}}
$s=$s.Replace($markers[0],'private readonly bool streamsExperimental; private bool StreamsAudio => IsCuda || IsParlerCuda || streamsExperimental;')
$replacement=@($markers[1],
    '            streamsExperimental=model=="scyllasband.engine" || model=="chatterbox.engine";',
    '            int experimentalLimit=int.TryParse(Environment.GetEnvironmentVariable("RT_AUDIT_CHUNK"),out var limit) && (limit==64 || limit==96 || limit==160) ? limit : 160;') -join [Environment]::NewLine
$s=$s.Replace($markers[1],$replacement)
$s=$s.Replace($markers[2],'chunkSize=streamsExperimental?experimentalLimit:key=="bark"?20:')
Set-Content -LiteralPath $worker -Value $s -Encoding UTF8
$service=Join-Path $build 'NativeTtsService.cs'
$s=Get-Content -LiteralPath $service -Raw
$old='(voice.Model=="xtts.engine" || voice.Model=="parler.engine")'
if(-not $s.Contains($old)){throw 'Missing service marker'}
$s=$s.Replace($old,'(voice.Model=="xtts.engine" || voice.Model=="parler.engine" || voice.Model=="scyllasband.engine" || voice.Model=="chatterbox.engine")')
Set-Content -LiteralPath $service -Value $s -Encoding UTF8
dotnet build "$build\RogueTraderGermanTTS.csproj" -c Release -o "$Stage\StreamingBuild" --nologo -v quiet
if($LASTEXITCODE -ne 0){throw 'Streaming test build failed'}

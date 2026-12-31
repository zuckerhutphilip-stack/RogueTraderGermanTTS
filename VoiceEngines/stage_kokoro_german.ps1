param([Parameter(Mandatory=$true)][string]$Audit)
$ErrorActionPreference='Stop'
$stage=Join-Path $Audit 'Experimental\NewSystemsAudit'
$models=Join-Path $Audit 'Experimental\NewSystems\kokoro-german'
$build=Join-Path $Audit 'Experimental\KokoroGermanBuild'
$lib=Join-Path (Split-Path $Audit) 'libcrispasr-windows-x86_64\bin'
$dir=Join-Path $stage 'Runtime\Engines\kokorode'
$worker=Join-Path $stage 'ModBuild\NativeVoiceWorker.cs'
if(!(Test-Path -LiteralPath "$build\KokoroGerman.exe")){throw 'Kokoro test worker missing'}
if(Test-Path -LiteralPath $dir){throw 'Kokoro staging directory already exists; preserve it for inspection'}
$backup=Join-Path $build 'NativeVoiceWorker.before-kokoro.cs'
Copy-Item -LiteralPath $worker -Destination $backup -ErrorAction Stop
$source=Get-Content -LiteralPath $worker -Raw
$marker='["kittentts.engine"]="SubtitldBridge.exe",'
if(!$source.Contains($marker)){throw 'Worker marker missing'}
$source=$source.Replace($marker,'["kokorode.engine"]="KokoroGerman.exe",'+[Environment]::NewLine+$marker)
$source=$source -replace '(?m)^(\s*adjustSpeed=.*?);', '$1 || key=="kokorode";'
New-Item -ItemType Directory -Path $dir | Out-Null
Copy-Item -LiteralPath "$build\KokoroGerman.exe" -Destination $dir
Get-ChildItem -LiteralPath $lib -File | Where-Object {$_.Name -eq 'crispasr.dll' -or $_.Name -like 'ggml*.dll'} | Copy-Item -Destination $dir
Get-ChildItem -LiteralPath $models -File | ForEach-Object {
    if($_.Extension -eq '.gguf' -or $_.Extension -eq '.md'){
        New-Item -ItemType HardLink -Path (Join-Path $dir $_.Name) -Target $_.FullName | Out-Null
    }
}
$voices=@('df_eva','dm_bernd','df_victoria','dm_martin')
$profiles=@(for($i=0;$i -lt $voices.Count;$i++){
    @{id="kokorode_$($voices[$i])";model='kokorode.engine';speaker_id=$i;gender_hint=if($i -in @(0,2)){'female'}else{'male'}}
})
@{profiles=$profiles} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$dir\profiles.json" -Encoding UTF8
Set-Content -LiteralPath $worker -Value $source -Encoding UTF8
dotnet build "$stage\ModBuild\RogueTraderGermanTTS.csproj" -c Release --nologo
if($LASTEXITCODE -ne 0){throw 'Test Mod build failed'}
Write-Output "Prepared $dir"

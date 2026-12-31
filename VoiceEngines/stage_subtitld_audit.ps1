param(
    [Parameter(Mandatory=$true)][string]$Repo,
    [Parameter(Mandatory=$true)][string]$Tts,
    [Parameter(Mandatory=$true)][string]$Addons,
    [Parameter(Mandatory=$true)][string]$Out,
    [switch]$Resume
)
$ErrorActionPreference='Stop'
if((Test-Path -LiteralPath $Out) -and -not $Resume){throw 'Use a new output directory'}
if(-not $Resume){
New-Item -ItemType Directory -Path $Out | Out-Null
}
$build=Join-Path $Out 'ModBuild'
$bridge=Join-Path $Out 'Bridge'
$runtime=Join-Path $Out 'Runtime'
if(-not $Resume){
New-Item -ItemType Directory -Path $build,$bridge,$runtime,"$runtime\Engines" | Out-Null
Get-ChildItem -LiteralPath $Repo -Filter '*.cs' -File | Copy-Item -Destination $build
Copy-Item -LiteralPath "$Repo\RogueTraderGermanTTS.csproj" -Destination $build
New-Item -ItemType Junction -Path "$build\UnityModManager" -Target "$Repo\UnityModManager" | Out-Null
$worker=Join-Path $build 'NativeVoiceWorker.cs'
$source=Get-Content -LiteralPath $worker -Raw
$marker='["parler.engine"]="Parler.exe",'
if(-not $source.Contains($marker)){throw 'Worker marker missing'}
$source=$source.Replace($marker,($marker + "`r`n            " +
    '["scyllasband.engine"]="SubtitldBridge.exe",'+ "`r`n            " +
    '["chatterbox.engine"]="SubtitldBridge.exe",'))
Set-Content -LiteralPath $worker -Value $source -Encoding UTF8
Get-ChildItem -LiteralPath $Tts -File -Filter '*.json' | Copy-Item -Destination $runtime
Get-ChildItem -LiteralPath $Tts -Directory | Where-Object Name -ne 'Engines' | ForEach-Object {
    New-Item -ItemType Junction -Path (Join-Path $runtime $_.Name) -Target $_.FullName | Out-Null
}
Get-ChildItem -LiteralPath "$Tts\Engines" -Directory | ForEach-Object {
    New-Item -ItemType Junction -Path (Join-Path "$runtime\Engines" $_.Name) -Target $_.FullName | Out-Null
}
} else {
    $worker=Join-Path $build 'NativeVoiceWorker.cs'
    (Get-Content -LiteralPath $worker -Raw).Replace('process.Kill(entireProcessTree:true);','process.Kill();') |
        Set-Content -LiteralPath $worker -Encoding UTF8
}
Copy-Item -LiteralPath "$Repo\VoiceEngines\SubtitldBridge.cs.txt" -Destination "$bridge\Program.cs"
@'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>
'@ | Set-Content -LiteralPath "$bridge\SubtitldBridge.csproj" -Encoding UTF8
dotnet build "$bridge\SubtitldBridge.csproj" -c Release --nologo
if($LASTEXITCODE -ne 0){throw 'Bridge build failed'}
dotnet build "$build\RogueTraderGermanTTS.csproj" -c Release --nologo
if($LASTEXITCODE -ne 0){throw 'Test mod build failed'}
$sets=[ordered]@{
    scyllasband=@('scylla','ariadne','felix','gwen','ink','kincade','max','orpheus','poppy','priya','rex','stone','thistle','tuesday')
    chatterbox=@('chatterbox-de-woman','chatterbox-de-man','chatterbox-en-woman','chatterbox-en-man','chatterbox-pt-woman','chatterbox-pt-man','chatterbox-fr-woman','chatterbox-fr-man')
}
$cases=@()
$index=0
foreach($name in $sets.Keys){
    $dir=Join-Path "$runtime\Engines" $name
    New-Item -ItemType Directory -Path $dir | Out-Null
    Copy-Item -Path "$bridge\bin\Release\net10.0\*" -Destination $dir -Recurse
    $voices=$sets[$name]
    @{exe=(Join-Path $Addons "$name\bin\$name-addon.exe");models=(Join-Path $Addons 'Modelle');voices=$voices} |
        ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$dir\bridge.json" -Encoding UTF8
    $profiles=@()
    for($i=0;$i -lt $voices.Count;$i++){
        $id=$name+'_'+$voices[$i].Replace('-','_')
        $profiles+=@{id=$id;model="$name.engine";speaker_id=$i;gender_hint='unknown'}
        $cases+=@{key="$id|neutral|short";profile=$id;emotion='neutral';sentence='short';text='Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!'}
    }
    @{profiles=$profiles} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$dir\profiles.json" -Encoding UTF8
}
$cases | ForEach-Object {$_ | ConvertTo-Json -Compress} | Set-Content -LiteralPath "$Out\cases.jsonl" -Encoding UTF8
Write-Output "Experimental build prepared at $Out"

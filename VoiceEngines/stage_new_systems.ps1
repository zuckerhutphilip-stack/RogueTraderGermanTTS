param(
    [Parameter(Mandatory=$true)][string]$Repo,
    [Parameter(Mandatory=$true)][string]$Experimental,
    [Parameter(Mandatory=$true)][string[]]$Systems
)
$ErrorActionPreference='Stop'
$excluded=@('bark','chatterbox','humaneness','kani','kittentts','kokorode','kugel','libra-tts','ming','moss','omnivoice','orpheus','orpheussynth','parler','phonon','voxcpm','voxtral','zonos')
foreach($name in $Systems){if($name -in $excluded){throw "System nicht in der Mod-Auswahl: $name"}}
$out=Join-Path $Experimental 'NewSystemsAudit'
$stage=Join-Path $Experimental 'NewSystems'
if(Test-Path $out){throw 'Use a fresh audit directory; existing results are preserved.'}
New-Item -ItemType Directory -Path $out,"$out\ModBuild","$out\Runtime","$out\Runtime\Engines","$out\Results" | Out-Null
Get-ChildItem -LiteralPath $Repo -Filter '*.cs' -File | Copy-Item -Destination "$out\ModBuild"
Copy-Item -LiteralPath "$Repo\RogueTraderGermanTTS.csproj" -Destination "$out\ModBuild"
New-Item -ItemType Junction -Path "$out\ModBuild\UnityModManager" -Target "$Repo\UnityModManager" | Out-Null
$worker="$out\ModBuild\NativeVoiceWorker.cs"
$source=Get-Content -LiteralPath $worker -Raw
$marker='["qwen.engine"]="QwenVoice.exe",'
if(-not $source.Contains($marker)){throw 'Worker marker missing'}
$extra=($Systems | ForEach-Object {'["'+$_+'.engine"]="SubtitldBridge.exe",'} ) -join "`r`n"
Set-Content -Encoding UTF8 $worker ($source.Replace($marker,$marker+"`r`n"+$extra))
$base=Join-Path $Experimental 'Runtime'
Get-ChildItem -LiteralPath $base -File -Filter '*.json' | Copy-Item -Destination "$out\Runtime"
Get-ChildItem -LiteralPath $base -Directory | Where-Object Name -ne 'Engines' | ForEach-Object {
    New-Item -ItemType Junction -Path (Join-Path "$out\Runtime" $_.Name) -Target $_.FullName | Out-Null
}
Get-ChildItem -LiteralPath "$base\Engines" -Directory | ForEach-Object {
    New-Item -ItemType Junction -Path (Join-Path "$out\Runtime\Engines" $_.Name) -Target $_.FullName | Out-Null
}
foreach($name in $Systems){
    $dir=Join-Path "$out\Runtime\Engines" $name
    New-Item -ItemType Directory -Path $dir | Out-Null
    Copy-Item -Path "$Experimental\Bridge\bin\Release\net10.0\*" -Destination $dir -Recurse
    $m=(Get-Content -LiteralPath "$stage\$name\staged.json" -Raw | ConvertFrom-Json).manifest
    $voices=@($m.voices | Where-Object {($_.language -in @('de','*')) -and -not $_.requires -and $_.id -notmatch 'described'})
    if($voices.Count -eq 0){throw "No fixed voices for $name"}
    $exe=Join-Path "$stage\$name" $m.executable
    if(-not (Test-Path $exe)){$exe+='.exe'}
    @{exe=$exe;models="$stage\Models";voices=@($voices | ForEach-Object {$_.id})} |
        ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 "$dir\bridge.json"
    $profiles=@()
    for($i=0;$i -lt $voices.Count;$i++){
        $id=$name+'_'+$voices[$i].id.Replace('-','_')
        $profiles+=@{id=$id;model="$name.engine";speaker_id=$i;gender_hint='unknown'}
    }
    @{profiles=$profiles} | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 "$dir\profiles.json"
}
dotnet build "$out\ModBuild\RogueTraderGermanTTS.csproj" -c Release --nologo
if($LASTEXITCODE -ne 0){throw 'Test build failed'}
Write-Output "Prepared $out"

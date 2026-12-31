param([Parameter(Mandatory=$true)][string]$BackupRoot)
throw 'Obsolete 23-package exclusion plan. No profiles changed.'
$ErrorActionPreference='Stop'
$engineRoot="$env:USERPROFILE\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS\TTS\Engines"
$root=(Resolve-Path -LiteralPath $engineRoot).Path
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\NativeSpeechBudget119.cs') -Raw
$names=@([regex]::Matches($source,'"([a-z0-9]+)\.engine"') | ForEach-Object {$_.Groups[1].Value} | Sort-Object -Unique)
if($names.Count -ne 23){throw 'Unexpected exclusion list'}
if(Test-Path -LiteralPath $BackupRoot){throw 'Backup destination already exists'}
$items=@()
foreach($name in $names){
    $path=Join-Path $root "$name\profiles.json"
    $file=Get-Item -LiteralPath $path
    if(($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
       ((Get-Item -LiteralPath $file.DirectoryName).Attributes -band [IO.FileAttributes]::ReparsePoint)){
        throw "Unexpected link: $path"
    }
    $json=Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    if(@($json.profiles).Count -eq 0 -or @($json.profiles | Where-Object model -ne "$name.engine").Count -gt 0){
        throw "Unexpected profiles: $name"
    }
    $items+= [pscustomobject]@{Name=$name;Path=$path;Count=@($json.profiles).Count;Hash=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
}
New-Item -ItemType Directory -Path $BackupRoot | Out-Null
foreach($item in $items){
    $backup=Join-Path $BackupRoot ($item.Name+'.profiles.json')
    Copy-Item -LiteralPath $item.Path -Destination $backup
    if((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $item.Hash){throw 'Backup verification failed'}
}
$items | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $BackupRoot 'manifest.json') -Encoding UTF8
$changed=@()
try{
    foreach($item in $items){
        if((Get-FileHash -LiteralPath $item.Path -Algorithm SHA256).Hash -ne $item.Hash){throw 'Profile changed during backup'}
        $temp=$item.Path+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
        [IO.File]::WriteAllText($temp,'{"profiles":[]}',[Text.UTF8Encoding]::new($false))
        [IO.File]::Replace($temp,$item.Path,(Join-Path $BackupRoot ($item.Name+'.replaced.json')))
        $changed+=$item
        if(@((Get-Content -LiteralPath $item.Path -Raw | ConvertFrom-Json).profiles).Count -ne 0){throw 'Verification failed'}
    }
}catch{
    foreach($item in $changed){Copy-Item -LiteralPath (Join-Path $BackupRoot ($item.Name+'.profiles.json')) -Destination $item.Path -Force}
    throw
}
"Disabled $($changed.Count) engines, $((($changed|Measure-Object Count -Sum).Sum)) profiles. Backup: $BackupRoot"

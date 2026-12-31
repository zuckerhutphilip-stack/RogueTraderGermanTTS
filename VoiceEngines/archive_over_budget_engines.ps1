param([Parameter(Mandatory=$true)][string]$BackupRoot)
throw 'Obsolete 23-package archive plan. No files moved.'
$ErrorActionPreference='Stop'
$mod="$env:USERPROFILE\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS"
$root=(Resolve-Path -LiteralPath (Join-Path $mod 'TTS\Engines')).Path
$backup=[IO.Path]::GetFullPath($BackupRoot)
if([IO.Path]::GetPathRoot($root) -ne [IO.Path]::GetPathRoot($backup)){throw 'Backup must be on the same volume'}
if(Test-Path -LiteralPath $backup){throw 'Backup destination already exists'}
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\NativeSpeechBudget119.cs') -Raw
$names=@([regex]::Matches($source,'"([a-z0-9]+)\.engine"') | ForEach-Object {$_.Groups[1].Value} | Sort-Object -Unique)
if($names.Count -ne 23){throw 'Unexpected exclusion list'}
function Test-GameOrModProcess {
    $running=@(Get-CimInstance Win32_Process | Where-Object {
        $_.Name -eq 'WH40KRT.exe' -or ($_.ExecutablePath -and $_.ExecutablePath.StartsWith($mod+'\',[StringComparison]::OrdinalIgnoreCase))
    })
    return $running.Count -gt 0
}
Write-Output 'Waiting for the game and mod processes to close.'
while(Test-GameOrModProcess){Start-Sleep -Seconds 15}
Start-Sleep -Seconds 10
if(Test-GameOrModProcess){throw 'Game restarted; no files moved'}
$items=@()
foreach($name in $names){
    $path=Join-Path $root $name
    $dir=Get-Item -LiteralPath $path
    if(-not $dir.PSIsContainer -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Unsafe directory: $path"}
    $profiles=Get-Content -LiteralPath (Join-Path $path 'profiles.json') -Raw | ConvertFrom-Json
    if(@($profiles.profiles).Count -ne 0){throw "Profiles still enabled: $name"}
    $links=@(Get-ChildItem -LiteralPath $path -Recurse -Force -Attributes ReparsePoint)
    if($links.Count -ne 0){throw "Directory contains links requiring review: $name"}
    $items+= [pscustomobject]@{Name=$name;Source=$path;Destination=(Join-Path $backup $name)}
}
New-Item -ItemType Directory -Path $backup | Out-Null
$items | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $backup 'manifest.json') -Encoding UTF8
$moved=@()
try{
    foreach($item in $items){
        if(Test-GameOrModProcess){throw 'Game started during move'}
        [IO.Directory]::Move($item.Source,$item.Destination)
        $moved+=$item
    }
}catch{
    foreach($item in $moved){if(-not (Test-Path -LiteralPath $item.Source)){[IO.Directory]::Move($item.Destination,$item.Source)}}
    throw
}
Write-Output "Archived $($moved.Count) engine directories to $backup"

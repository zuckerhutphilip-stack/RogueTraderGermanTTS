param(
    [Parameter(Mandatory=$true)][string]$Runner,
    [Parameter(Mandatory=$true)][string]$Repo,
    [Parameter(Mandatory=$true)][string]$Runtime,
    [Parameter(Mandatory=$true)][string]$GameManaged,
    [Parameter(Mandatory=$true)][string]$InstalledDll,
    [Parameter(Mandatory=$true)][string]$Cases,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference = 'Stop'
$resultFile = Join-Path $Output 'results.jsonl'
$stalls = 0
while ($true) {
    $before = if (Test-Path -LiteralPath $resultFile) { (Get-Content -LiteralPath $resultFile | Measure-Object -Line).Lines } else { 0 }
    & dotnet $Runner $Repo $Runtime $GameManaged $InstalledDll $Cases $Output 1440
    $code = $LASTEXITCODE
    if ($code -ne 75) { Write-Output "Runner stopped with code $code"; exit $code }
    $after = if (Test-Path -LiteralPath $resultFile) { (Get-Content -LiteralPath $resultFile | Measure-Object -Line).Lines } else { 0 }
    if ($after -le $before) { $stalls++ } else { $stalls = 0 }
    if ($stalls -ge 3) { Write-Output 'Stopped after three attempts without progress'; exit 75 }
    Write-Output "GPU memory pressure. Resuming after worker shutdown; records $after."
    Start-Sleep -Seconds 20
}

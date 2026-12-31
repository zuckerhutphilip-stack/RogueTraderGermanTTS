param([string]$ModPath = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
function Get-ContentSha256([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [Convert]::ToBase64String($sha.ComputeHash($stream)) }
    finally { $sha.Dispose(); $stream.Dispose() }
}
$root = [IO.Path]::GetFullPath($ModPath).TrimEnd('\') + '\'
$manifest = Join-Path $root 'Hardlinks.json'
if (-not (Test-Path -LiteralPath $manifest)) { throw 'Hardlink-Liste fehlt.' }
$links = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json
$count = 0
foreach ($link in $links) {
    $source = [IO.Path]::GetFullPath((Join-Path $root $link.source))
    $target = [IO.Path]::GetFullPath((Join-Path $root $link.target))
    if (-not $source.StartsWith($root, [StringComparison]::OrdinalIgnoreCase) -or
        -not $target.StartsWith($root, [StringComparison]::OrdinalIgnoreCase) -or $source -eq $target) {
        throw 'Ungültiger Pfad in der Hardlink-Liste.'
    }
    if (-not (Test-Path -LiteralPath $source -PathType Leaf) -or
        -not (Test-Path -LiteralPath $target -PathType Leaf)) { continue }
    if ((Get-Item -LiteralPath $target).LinkType -eq 'HardLink') {
        $names = & fsutil.exe hardlink list $source 2>$null
        $relativeTarget = $target.Substring([IO.Path]::GetPathRoot($target).Length - 1)
        if ($LASTEXITCODE -eq 0 -and $names -contains $relativeTarget) { continue }
    }
    if ((Get-Item -LiteralPath $source).Length -ne (Get-Item -LiteralPath $target).Length) { continue }
    if ((Get-ContentSha256 $source) -ne (Get-ContentSha256 $target)) { continue }
    $temp = $target + '.rtlink-' + [Guid]::NewGuid().ToString('N')
    $replaceBackup = $temp + '.old'
    try {
        New-Item -ItemType HardLink -Path $temp -Target $source | Out-Null
        [IO.File]::Replace($temp, $target, $replaceBackup)
        $count++
    } catch {
        Write-Warning "Hardlink uebersprungen: $target ($($_.Exception.Message))"
    } finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
        if ((Test-Path -LiteralPath $replaceBackup) -and (Test-Path -LiteralPath $target)) {
            Remove-Item -LiteralPath $replaceBackup
        }
    }
}
Write-Output "$count Hardlinks eingerichtet."

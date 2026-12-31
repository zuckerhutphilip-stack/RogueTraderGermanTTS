param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$base='https://huggingface.co'
$files=@(
    @('cstr/kokoro-de-hui-base-GGUF','77d32b1d18f2815f9403d43e96bb3ff270c4ca13','kokoro-de-hui-base-f16.gguf','af1b5339f936635e711fcb1e2aa0f60fb505ff00f55743bc11708d98d4dabaa5'),
    @('cstr/kokoro-de-hui-base-GGUF','77d32b1d18f2815f9403d43e96bb3ff270c4ca13','kokoro-de-hui-base-q8_0.gguf','882cfc97596128c362d74f8d5de80e554bf6209b432e9176637534f9b338fd5a'),
    @('cstr/kokoro-voices-GGUF','1c98db113c69e3feef9644cf0aaec5c0bea02a8e','kokoro-voice-df_eva.gguf','3942404617a4a77728a46b54ead8bbc4dd799128784e071ee37c941a08acc674'),
    @('cstr/kokoro-voices-GGUF','1c98db113c69e3feef9644cf0aaec5c0bea02a8e','kokoro-voice-dm_bernd.gguf','b2c075a3d78b35d169ae0839228705a6aa05c0d66cabe9d5f4a841f32a4b2050'),
    @('cstr/kokoro-voices-GGUF','1c98db113c69e3feef9644cf0aaec5c0bea02a8e','kokoro-voice-df_victoria.gguf','ef7b5021f1f2c77c12d4423a22a31b214c3bfc7eb36c615ca54d5f13ccdba8d1'),
    @('cstr/kokoro-voices-GGUF','1c98db113c69e3feef9644cf0aaec5c0bea02a8e','kokoro-voice-dm_martin.gguf','7eda2f6da5571e041b2d737f73bad4fdcebd939759de4d1b075b841543e53a29')
)
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
if((Get-PSDrive C).Free -lt (10GB+512MB)){throw '10 GiB reserve would be at risk'}
foreach($f in $files){
    $path=Join-Path $Destination $f[2]
    if(Test-Path -LiteralPath $path){
        if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $f[3]){throw "Existing file differs: $path"}
        continue
    }
    $part=$path+'.part'
    Invoke-WebRequest -Uri "$base/$($f[0])/resolve/$($f[1])/$($f[2])" -OutFile $part
    if((Get-FileHash -LiteralPath $part -Algorithm SHA256).Hash.ToLowerInvariant() -ne $f[3]){throw "Checksum mismatch: $part"}
    Move-Item -LiteralPath $part -Destination $path
    Write-Output ("Verified "+$f[2])
}
foreach($repo in @('cstr/kokoro-de-hui-base-GGUF','cstr/kokoro-voices-GGUF')){
    $rev=if($repo -like '*hui*'){'77d32b1d18f2815f9403d43e96bb3ff270c4ca13'}else{'1c98db113c69e3feef9644cf0aaec5c0bea02a8e'}
    Invoke-WebRequest -Uri "$base/$repo/resolve/$rev/README.md" -OutFile (Join-Path $Destination (($repo.Split('/')[1])+'-model-card.md'))
}
$files | ForEach-Object {[pscustomobject]@{Repository=$_[0];Revision=$_[1];File=$_[2];SHA256=$_[3]}} |
    ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $Destination 'sources-sha256.json')

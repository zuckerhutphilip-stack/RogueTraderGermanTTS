"""GitHub-Release-Dateien unterhalb der Größenbegrenzung vorbereiten."""
import argparse, hashlib, json, os, shutil
from pathlib import Path
from package_github import SplitFile, digest, PART_SIZE, RESERVE

p=argparse.ArgumentParser()
p.add_argument("manual",type=Path)
p.add_argument("installer",type=Path)
p.add_argument("output",type=Path)
a=p.parse_args()
if not a.manual.is_file() or not (a.installer/"RogueTraderGermanTTS_1.0.0_Setup.exe").is_file():
    raise SystemExit("Handversion oder Installer fehlt.")
a.output.mkdir(parents=True,exist_ok=True)
base=a.output/a.manual.name
existing=sorted(a.output.glob(base.name+".???"))
if existing:
    h=hashlib.sha256()
    for part in existing:
        with part.open("rb") as f:
            for chunk in iter(lambda:f.read(4*1024**2),b""):h.update(chunk)
    if h.hexdigest()!=digest(a.manual): raise ValueError("Vorhandene ZIP-Teile stimmen nicht überein.")
    files=existing
else:
    stream=SplitFile(base)
    try:
        with a.manual.open("rb") as f: shutil.copyfileobj(f,stream,4*1024**2)
    finally:
        stream.close()
    files=[path for path,_ in stream.parts]
for src in sorted(a.installer.glob("RogueTraderGermanTTS_1.0.0_Setup*")):
    if src.is_file():
        if src.stat().st_size>PART_SIZE: raise ValueError("Installer-Teil zu groß: "+src.name)
        dest=a.output/src.name
        if not dest.exists(): os.link(src,dest)
        elif not os.path.samefile(src,dest): raise ValueError("Unbekannte Zieldatei: "+str(dest))
        files.append(a.output/src.name)
manifest=[{"name":f.name,"bytes":f.stat().st_size,"sha256":digest(f)} for f in files]
(a.output/"SHA256.json").write_text(json.dumps(manifest,indent=2),encoding="utf8")
(a.output/"Handversion-zusammenfuegen.ps1").write_text("""$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$parts = Get-ChildItem -LiteralPath $root -Filter 'RogueTraderGermanTTS_1.0.0_Manuell.zip.???' | Sort-Object Name
if (-not $parts) { throw 'ZIP-Teile fehlen.' }
$out = Join-Path $root 'RogueTraderGermanTTS_1.0.0_Manuell.zip'
$target = [IO.File]::Open($out, [IO.FileMode]::CreateNew)
try {
    foreach ($part in $parts) {
        $input = [IO.File]::OpenRead($part.FullName)
        try { $input.CopyTo($target) } finally { $input.Dispose() }
    }
} finally { $target.Dispose() }
Write-Output $out
""",encoding="utf-8-sig")
(a.output/"README.txt").write_text("""Rogue Trader German TTS 1.0.0

Installer
Alle Setup-Dateien (EXE und BIN) in denselben Ordner laden.
Die EXE starten. Das Spiel vorher schließen.

Handversion
Alle ZIP-Teile (.001, .002 usw.) und Handversion-zusammenfuegen.ps1
in denselben Ordner laden. Das PowerShell-Skript ausführen.
Danach das entstandene ZIP entpacken und den enthaltenen Mod-Ordner
wie in README.txt im ZIP beschrieben installieren.
SHA256.json enthält die Prüfsummen der heruntergeladenen Dateien.
""",encoding="utf8")
print("GitHub-Dateien:",len(files))

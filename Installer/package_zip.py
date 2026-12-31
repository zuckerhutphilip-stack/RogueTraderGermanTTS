import argparse
import shutil
from pathlib import Path
import zipfile
from audit_nexus import audit

parser = argparse.ArgumentParser()
parser.add_argument("mod", type=Path)
parser.add_argument("archive", type=Path)
args = parser.parse_args()
mod = args.mod.resolve()
archive = args.archive.resolve()
if not (mod / "Info.json").is_file() or archive.exists():
    raise SystemExit("Mod-Ordner fehlt oder ZIP existiert bereits.")
archives = [f["datei"] for f in audit(mod) if f["art"] in {"archiv", "archiv_unbekannt"}]
if archives:
    raise SystemExit("Verschachtelte Archive im Mod-Ordner: " + ", ".join(archives))
archive.parent.mkdir(parents=True, exist_ok=True)
files = sorted(p for p in mod.rglob("*") if p.is_file())
with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED,
                     compresslevel=1, allowZip64=True) as z:
    for i, p in enumerate(files):
        if shutil.disk_usage(archive.parent).free < 10 * 1024**3 + 32 * 1024**2:
            raise RuntimeError("Speicherreserve erreicht.")
        z.write(p, p.relative_to(mod.parent).as_posix())
        if i % 100 == 0:
            print(f"{i}/{len(files)} · {p.name}", flush=True)
print(f"ZIP fertig · {archive.stat().st_size} Bytes", flush=True)

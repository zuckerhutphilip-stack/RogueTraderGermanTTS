"""Prepare native Kale frontend data or build-only translation inputs."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import urllib.request

here = Path(__file__).resolve().parent
parser = argparse.ArgumentParser()
parser.add_argument("target", type=Path)
parser.add_argument("--source", type=Path, help="Verified local download cache")
parser.add_argument("--development-source", action="store_true",
                    help="Prepare build-only module inputs outside the mod")
args = parser.parse_args()
target = args.target.resolve()
if target.exists():
    raise SystemExit("Target must not exist")
manifest = json.loads((here / "KalePlannerAssets.json").read_text(encoding="utf8"))
names = ("phony/phony_wasm_bg.wasm", "nrmlz/nrmlz_wasm_bg.wasm") if args.development_source else (
    "assets/frontend.json", "assets/german.lex", "assets/models.safetensors")
target.mkdir(parents=True)
for name in names:
    entry = manifest[name]
    dest = target / name
    dest.parent.mkdir(parents=True, exist_ok=True)
    if args.source:
        shutil.copyfile(args.source / name, dest)
    else:
        with urllib.request.urlopen(entry["url"], timeout=120) as src, dest.open("wb") as out:
            shutil.copyfileobj(src, out)
    h = hashlib.sha256()
    with dest.open("rb") as f:
        for block in iter(lambda: f.read(1024 * 1024), b""):
            h.update(block)
    if h.hexdigest() != entry["sha256"]:
        raise SystemExit("Checksum mismatch: " + name)
if not args.development_source:
    shutil.copy2(here / "KaleVocabulary.json", target / "vocabulary.json")
    shutil.copytree(here.parent / "Licenses/Source/Kale-Phony", target / "licenses")

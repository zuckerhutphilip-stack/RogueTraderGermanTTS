"""Stellt gemeinsam gespeicherte Originalmodelle in einem Testpaket wieder her."""
import argparse
import hashlib
import json
from pathlib import Path
import shlex


def restore(root, name, entry):
    dest = (root / name).resolve()
    if not dest.is_relative_to(root):
        raise ValueError("Ungültiges Ziel")
    manifest = Path(str(dest) + ".rtshared")
    if dest.exists():
        digest = hashlib.sha256()
        with dest.open("rb") as stream:
            for chunk in iter(lambda: stream.read(4 * 1024**2), b""):
                digest.update(chunk)
        if dest.stat().st_size != entry["size"] or digest.hexdigest() != entry["sha256"]:
            raise ValueError("Vorhandenes Modell weicht ab: " + name)
        return manifest
    lines = manifest.read_text(encoding="utf-8-sig").splitlines()
    magic, size, count = lines[0].split()
    if magic != "RTSHARED1" or int(size) != entry["size"] or len(lines) != int(count) + 1:
        raise ValueError("Ungültiges Modellverzeichnis: " + name)
    temp = dest.with_name(dest.name + ".restore-tmp")
    digest = hashlib.sha256()
    position = 0
    try:
        with temp.open("xb") as out:
            for line in lines[1:]:
                start, length, offset, source = shlex.split(line, posix=True)
                start, length, offset = int(start), int(length), int(offset)
                part = (dest.parent / source).resolve()
                if not part.is_relative_to(root / "TTS" / "Shared") or start != position or length < 0 or offset < 0:
                    raise ValueError("Ungültiger Modellabschnitt")
                with part.open("rb") as inp:
                    inp.seek(offset)
                    remaining = length
                    while remaining:
                        chunk = inp.read(min(remaining, 4 * 1024**2))
                        if not chunk:
                            raise EOFError(part)
                        out.write(chunk)
                        digest.update(chunk)
                        remaining -= len(chunk)
                position += length
        if position != int(size) or digest.hexdigest() != entry["sha256"]:
            raise ValueError("Prüfsumme stimmt nicht: " + name)
        temp.rename(dest)
    except Exception:
        if temp.exists():
            temp.unlink()
        raise
    return manifest


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("mod", type=Path)
    parser.add_argument("--group", choices=("Other", "GGUF24_qwen"), default="Other")
    parser.add_argument("--prune", action="store_true",
                        help="Ersetzte Verzeichnisse nur im entpackten Test- oder Veröffentlichungspaket entfernen.")
    args = parser.parse_args()
    root = args.mod.resolve()
    index = root / "TTS" / "Shared" / args.group / "manifest.json"
    if not index.is_file():
        raise FileNotFoundError(index)
    entries = json.loads(index.read_text(encoding="utf-8-sig"))
    restored = []
    for name, entry in entries.items():
        if not Path(str(root / name) + ".rtshared").is_file():
            print("Kein aktives Modell im Paket:", name, flush=True)
            continue
        restored.append(restore(root, name, entry))
        print("SHA256 bestätigt:", name, flush=True)
    if args.prune:
        # Erst prüfen, ob andere Modelle noch Dateien aus Other verwenden.
        other = index.parent.resolve()
        replaced = set(restored)
        for manifest in root.rglob("*.rtshared"):
            if manifest in replaced:
                continue
            for line in manifest.read_text(encoding="utf-8-sig").splitlines()[1:]:
                source = shlex.split(line, posix=True)[3]
                if (manifest.parent / source).resolve().is_relative_to(other):
                    raise ValueError("Weiterhin benötigter Modellabschnitt: " + str(manifest))
        for manifest in restored:
            manifest.unlink()
        for path in sorted(other.rglob("*"), key=lambda p: len(p.parts), reverse=True):
            if path.is_file():
                path.unlink()
            elif path.is_dir():
                path.rmdir()
        other.rmdir()
    print("Wiederhergestellt:", len(restored))
    if not args.prune:
        print("Gemeinsame Dateien und Manifeste wurden zur Prüfung beibehalten.")


if __name__ == "__main__":
    main()

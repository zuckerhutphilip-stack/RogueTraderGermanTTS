"""Create a GitHub release ZIP as sub-2-GiB byte parts without a second full copy."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import shutil
import zipfile

PART_SIZE = 1900 * 1024**2
RESERVE = 10 * 1024**3


class SplitFile:
    def __init__(self, base):
        self.base = base
        self.parts = []
        self.pos = self.length = 0
        self.next_check = 0

    def tell(self):
        return self.pos

    def seekable(self):
        return True

    def seek(self, offset, whence=io.SEEK_SET):
        pos = offset if whence == io.SEEK_SET else self.pos + offset if whence == io.SEEK_CUR else self.length + offset
        if pos < 0 or pos > self.length:
            raise ValueError("Invalid seek")
        self.pos = pos
        return pos

    def write(self, data):
        view = memoryview(data)
        total = len(view)
        while view:
            index, offset = divmod(self.pos, PART_SIZE)
            if index == len(self.parts):
                path = Path(str(self.base) + f".{index + 1:03d}")
                self.parts.append((path, path.open("xb+")))
            f = self.parts[index][1]
            count = min(len(view), PART_SIZE - offset)
            if self.pos >= self.next_check:
                if shutil.disk_usage(self.base.parent).free < RESERVE + count + 32 * 1024**2:
                    raise OSError("Speicherreserve erreicht")
                self.next_check = self.pos + 64 * 1024**2
            f.seek(offset)
            f.write(view[:count])
            self.pos += count
            self.length = max(self.length, self.pos)
            view = view[count:]
        return total

    def flush(self):
        for _, f in self.parts:
            f.flush()

    def close(self):
        for _, f in self.parts:
            f.close()


def digest(path):
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(4 * 1024**2), b""):
            h.update(chunk)
    return h.hexdigest()


def main():
    p = argparse.ArgumentParser()
    p.add_argument("manual", type=Path)
    p.add_argument("installer", type=Path)
    p.add_argument("output", type=Path)
    args = p.parse_args()
    files = [args.manual, *sorted(args.installer.glob("RogueTraderGermanTTS_1.0.0_Setup*"))]
    if not args.manual.is_file() or not any(f.suffix == ".exe" for f in files):
        raise SystemExit("Manuelles ZIP oder Installer fehlt")
    args.output.mkdir(parents=True, exist_ok=True)
    base = args.output / "RogueTraderGermanTTS_1.0.0_GitHub.zip"
    if list(args.output.glob(base.name + ".*")):
        raise SystemExit("Ausgabeteile existieren bereits")
    stream = SplitFile(base)
    try:
        with zipfile.ZipFile(stream, "w", compression=zipfile.ZIP_STORED, allowZip64=True) as z:
            for f in files:
                print("Paket:", f.name, flush=True)
                info = zipfile.ZipInfo.from_file(f, ("Manuell/" if f == args.manual else "Installer/") + f.name)
                info.compress_type = zipfile.ZIP_STORED
                with f.open("rb") as src, z.open(info, "w", force_zip64=True) as dst:
                    shutil.copyfileobj(src, dst, 4 * 1024**2)
    finally:
        stream.close()
    manifest = [{"name": f.name, "bytes": f.stat().st_size, "sha256": digest(f)} for f, _ in stream.parts]
    (args.output / "GitHub-Teile.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print("Fertig:", len(manifest), "Teile", flush=True)


if __name__ == "__main__":
    main()

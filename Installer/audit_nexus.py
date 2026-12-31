"""Prüft ein entpacktes Mod-Paket auf verschachtelte Archive und Programme.

Modellcontainer werden gesondert gemeldet. Eine Meldung ist keine Aussage
über die Annahme durch Nexus.
"""
import argparse
import collections
import json
from pathlib import Path
import struct
import zipfile


MODEL_SUFFIXES = {".pt", ".pth", ".npz", ".safetensors", ".onnx", ".gguf"}
ARCHIVE_SUFFIXES = {".zip", ".7z", ".rar", ".gz", ".tar", ".bz2", ".xz", ".whl"}


def inspect(path):
    with path.open("rb") as stream:
        header = stream.read(8)
        if header[:2] == b"MZ":
            stream.seek(0x3C)
            offset = stream.read(4)
            if len(offset) == 4:
                stream.seek(struct.unpack("<I", offset)[0])
                pe = stream.read(24)
                if pe[:4] == b"PE\0\0" and len(pe) == 24:
                    flags = struct.unpack_from("<H", pe, 22)[0]
                    return "dll" if flags & 0x2000 else "programm"
            return "m_z_unklar"
    if zipfile.is_zipfile(path):
        if path.suffix.lower() in MODEL_SUFFIXES:
            return "modell_als_zip"
        return "archiv"
    if header.startswith((b"7z\xbc\xaf\x27\x1c", b"Rar!", b"\x1f\x8b", b"BZh", b"\xfd7zXZ\x00")):
        return "archiv"
    if path.suffix.lower() in ARCHIVE_SUFFIXES:
        return "archiv_unbekannt"
    if path.suffix.lower() in {".py", ".pyc", ".pyd", ".exe", ".cmd", ".bat", ".ps1", ".js", ".mjs"}:
        return "skript_oder_programm"
    return None


def audit(root):
    findings = []
    for path in sorted(root.rglob("*")):
        if path.is_file():
            kind = inspect(path)
            if kind:
                findings.append({"datei": path.relative_to(root).as_posix(), "art": kind,
                                 "bytes": path.stat().st_size})
    return findings


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("mod", type=Path)
    parser.add_argument("--report", type=Path)
    parser.add_argument("--strict", action="store_true",
                        help="Bei Archiven, Programmen und Skripten mit Fehlercode enden.")
    args = parser.parse_args()
    if not args.mod.is_dir():
        parser.error("Mod-Ordner fehlt")
    findings = audit(args.mod)
    report = {"anzahl": dict(collections.Counter(f["art"] for f in findings)),
              "fundstellen": findings}
    output = json.dumps(report, ensure_ascii=False, indent=2)
    if args.report:
        args.report.write_text(output + "\n", encoding="utf-8")
    print(json.dumps(report["anzahl"], ensure_ascii=False, indent=2))
    blocked = {"archiv", "archiv_unbekannt", "programm", "m_z_unklar", "skript_oder_programm"}
    return int(args.strict and any(f["art"] in blocked for f in findings))


if __name__ == "__main__":
    raise SystemExit(main())

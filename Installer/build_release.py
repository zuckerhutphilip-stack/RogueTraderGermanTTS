"""Prepare a release from an existing, licensed Windows mod installation."""
import argparse
import collections
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import subprocess
import sys
import zipfile
from audit_nexus import audit

RESERVE = 10 * 1024**3


def digest(path):
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(4 * 1024**2), b""):
            h.update(chunk)
    return h.hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--installed", type=Path, required=True)
    parser.add_argument("--build", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--zip", action="store_true")
    parser.add_argument("--native-reverb", type=Path, help="RTReverb.dll built with reverb_dll.cmd")
    parser.add_argument("--native-blue", type=Path, help="Directory with RTBlue.dll and blue_german.dll")
    parser.add_argument("--native-tiny", type=Path, help="RTTinyVoca.dll")
    parser.add_argument("--native-pocket", type=Path, help="RTPocket.dll für Pocket und PocketKokoro")
    parser.add_argument("--native-kale", type=Path, help="RTKale.dll")
    parser.add_argument("--native-kale-planner", type=Path, required=True, help="RTKalePlanner.dll")
    parser.add_argument("--native-ipa", type=Path, help="Ordner mit RTTinyTTS.dll")
    parser.add_argument("--kale-onnx", type=Path, required=True)
    parser.add_argument("--tinyvoca-onnx", type=Path, required=True)
    parser.add_argument("--onnx-runtime", type=Path, required=True, help="Ordner mit ONNX Runtime DLLs")
    args = parser.parse_args()
    for path in (args.kale_onnx,args.tinyvoca_onnx,args.onnx_runtime/"onnxruntime.dll"):
        if not path.is_file(): raise FileNotFoundError(path)
    if not args.native_reverb or not args.native_blue:
        parser.error("Für das Veröffentlichungspaket werden die nativen Reverb- und BlueTTS-Bibliotheken benötigt.")
    repo = Path(__file__).resolve().parents[1]
    target = args.output.resolve() / "staging" / "RogueTraderGermanTTS"
    if target.exists():
        raise SystemExit("Staging existiert bereits. Bitte einen neuen Ausgabeordner verwenden.")
    target.mkdir(parents=True)
    if shutil.disk_usage(target).free < RESERVE:
        raise SystemExit("Die Speicherreserve ist unterschritten.")
    identities = {}
    links = []
    omitted = []
    license_entries = json.loads((repo / "Licenses/Distribution/manifest.json").read_text(encoding="utf8"))
    external_licenses = {e["path"]: e["sha256"] for e in license_entries if not e["keep_paired"]}
    engines = args.installed / "TTS/Engines"
    native = args.native_reverb is not None
    if native:
        for path in [args.native_reverb, engines / "reverb/audiocpp.dll",
                     engines / "scyllasband/_internal/assets/libLiteRt.dll",
                     engines / "scyllasband/_internal/assets/scyllasband_native.dll",
                     ]:
            if not path.is_file():
                raise FileNotFoundError(path)
    runtime_archives = {
        f"TTS/Engines/{engine}/_internal/base_library.zip" for engine in (("bluetts",) if native else ("bluetts", "scyllasband"))
    }
    blue = args.native_blue
    if blue:
        runtime_archives.discard("TTS/Engines/bluetts/_internal/base_library.zip")
        revision = engines / "bluetts/Models/bluetts/39c4843019442bbf67e3980242549504b8583f2c"
        if not (revision / "frontend/polyg2p_data/de.lex").is_file() and not (engines / "bluetts/bundle/frontend/polyg2p_data/de.lex").is_file():
            raise ValueError("Missing supported BlueV3 revision")
        blue_target = target / "TTS/Engines/bluetts"
        blue_target.mkdir(parents=True)
        for lib in ("RTBlue.dll","blue_german.dll"):
            shutil.copy2(blue / lib, blue_target / lib)
    if args.native_tiny and not args.native_tiny.is_file():
        raise FileNotFoundError(args.native_tiny)
    if args.native_pocket and not args.native_pocket.is_file():
        raise FileNotFoundError(args.native_pocket)
    for path in (args.native_kale, args.native_kale_planner):
        if path and not path.is_file():
            raise FileNotFoundError(path)
    if args.native_ipa:
        for name in ("RTTinyTTS.dll",):
            if not (args.native_ipa / name).is_file():
                raise FileNotFoundError(args.native_ipa / name)
    for src in args.installed.rglob("*"):
        if not src.is_file():
            continue
        rel = src.relative_to(args.installed)
        name = rel.as_posix()
        parts = {p.lower() for p in rel.parts}
        if name.startswith("TTS/Engines/kale/planner/") and (
            src.suffix.lower() in {".exe", ".js", ".mjs", ".wasm"} or
            name in {"TTS/Engines/kale/planner/ready.flag", "TTS/Engines/kale/planner/package.json"} or
            name.startswith(("TTS/Engines/kale/planner/phony/", "TTS/Engines/kale/planner/nrmlz/"))
        ):
            omitted.append(name)
            continue
        if name == "TTS/Engines/kale/RTKalePlanner.dll":
            omitted.append(name)
            continue
        retired = ("TTS/voices/", "TTS/Engines/xtts/", "TTS/Engines/qwen/",
                   "TTS/Engines/anna/", "TTS/Shared/GGUF24_qwen/",
                   "TTS/Native/espeak-ng-data/")
        if name in {"Hardlinks.json","Merge-Assignments.ps1","Restore-Hardlinks.ps1",
                    "TTS/Charakterstimmen.1.0.0.json","TTS/Lizenzhinweis.txt"}:
            omitted.append(name)
            continue
        if name.startswith(retired) or name in {"TTS/Native/piper.dll", "TTS/Engines/IpaRuntime/OrtVoiceIpa.exe", "TTS/Sprecherprofile.json"}:
            omitted.append(name)
            continue
        replaced = (
            (args.native_kale and (name in {"TTS/Engines/kale/Kale.exe", "TTS/Engines/kale/RTKale.dll"}
                                  or name in {"TTS/Engines/kale/kale.pt", "TTS/Engines/kale/kale.pt.rtshared"})) or
            (args.native_ipa and (name.startswith("TTS/Engines/IpaRuntime/")
                                 or name in {"TTS/Engines/tinytts/RTTinyTTS.dll"}))
        )
        if replaced:
            omitted.append(name)
            continue
        if rel.parent == Path(".") and name.startswith("RogueTraderGermanTTS.dll.") and name.endswith(".cache"):
            omitted.append(name)
            continue
        if args.native_pocket and name in {
            "TTS/Engines/pocket/PocketVoice.exe", "TTS/Engines/pocketkokoro/PocketVoice.exe",
            "TTS/Engines/pocket/RTPocket.dll", "TTS/Engines/pocketkokoro/RTPocket.dll"
        }:
            omitted.append(name)
            continue
        if native and (name in {"TTS/Engines/reverb/Reverb.exe", "TTS/Engines/reverb/RTReverb.dll",
                                "TTS/Engines/tinytts/TinyTTS.exe",
                                "TTS/Engines/scyllasband/scyllasband-addon.exe"}
                       or (name.startswith("TTS/Engines/scyllasband/_internal/")
                           and not name.startswith("TTS/Engines/scyllasband/_internal/assets/"))
                       or name.endswith(".xnnpack-cache")):
            omitted.append(name)
            continue
        if (name in {"Info.json", "README.txt", "RogueTraderGermanTTS.dll", "Settings.xml",
                     "TTS/Charakterstimmen.json", "TTS/Aussprache.json",
                     "TTS/Aussprache_117_27_001_Modelle.json", "TTS/Ersatztexte.json", "TTS/Lizenzindex.txt"}
            or name in runtime_archives
            or parts.intersection({".git", "__pycache__", "logs", "cache"})
            or src.suffix.lower() in {".log", ".pyc", ".pdb", ".tmp", ".bak", ".ok"}):
            omitted.append(name)
            continue
        if name in external_licenses and digest(src) == external_licenses[name]:
            omitted.append(name)
            continue
        if native and name.startswith("TTS/Engines/scyllasband/Models/scyllasband/") and len(rel.parts)>=8:
            if rel.parts[6]!="litert":
                raise ValueError("Unexpected Scylla layout: "+name)
            rel = Path("TTS/Engines/scyllasband/bundle", *rel.parts[7:])
            name = rel.as_posix()
        old_torch = {"asmjit.dll","c10.dll","fbgemm.dll","libiomp5md.dll","libiompstubs5md.dll",
                     "torch_cpu.dll","torch.dll","tiny6.pt","tiny6.pt.rtshared","TinyVoca.exe",
                     "onnxruntime.dll","onnxruntime_providers_shared.dll"}
        if (name.startswith("TTS/Engines/kale/") or name.startswith("TTS/Engines/tinyvoca/")) and src.name in old_torch:
            omitted.append(name)
            continue
        if name in {"TTS/Engines/kale/kale.onnx","TTS/Engines/tinyvoca/tiny6.onnx",
                    "TTS/Engines/tinyvoca/RTTinyVoca.dll"}:
            omitted.append(name)
            continue
        if args.native_tiny and name == "TTS/Engines/tinyvoca/TinyVoca.exe":
            omitted.append(name)
            continue
        if blue and name.startswith("TTS/Engines/bluetts/"):
            if name in {"TTS/Engines/bluetts/onnxruntime.dll","TTS/Engines/bluetts/onnxruntime_providers_shared.dll"}:
                continue
            if name.startswith("TTS/Engines/bluetts/bundle/"):
                pass
            elif name.startswith("TTS/Engines/bluetts/_internal/onnxruntime/capi/") and src.name in {"onnxruntime.dll","onnxruntime_providers_shared.dll"}:
                continue  # Gemeinsame ONNX-Runtime wird unten aus der geprüften Version ergänzt.
            elif src.is_relative_to(revision):
                if src.suffix.lower() in {".npz",".ok"}:
                    continue
                rel = Path("TTS/Engines/bluetts/bundle") / src.relative_to(revision)
            elif not (name.startswith("TTS/Engines/bluetts/Licenses/") or name in {"TTS/Engines/bluetts/voices.json","TTS/Engines/bluetts/profiles.json"}):
                continue
            name = rel.as_posix()
        dest = target / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        st = src.stat()
        identity = (st.st_dev, st.st_ino)
        if st.st_ino and identity in identities:
            canonical = identities[identity]
            os.link(target / canonical, dest)
            links.append({"source": canonical, "target": name})
        else:
            # Staging is read-only with respect to these shared file contents.
            os.link(src, dest)
            if st.st_ino:
                identities[identity] = name
    if native:
        shutil.copy2(args.native_reverb, target / "TTS/Engines/reverb/RTReverb.dll")
    if args.native_tiny:
        shutil.copy2(args.native_tiny,target / "TTS/Engines/tinyvoca/RTTinyVoca.dll")
    if args.native_pocket:
        pocket = target / "TTS/Engines/pocket/RTPocket.dll"
        kokoro = target / "TTS/Engines/pocketkokoro/RTPocket.dll"
        shutil.copy2(args.native_pocket, pocket)
        try:
            os.link(pocket, kokoro)
            links.append({"source": pocket.relative_to(target).as_posix(),
                          "target": kokoro.relative_to(target).as_posix()})
        except OSError:
            shutil.copy2(pocket, kokoro)
    if args.native_kale:
        shutil.copy2(args.native_kale, target / "TTS/Engines/kale/RTKale.dll")
    shutil.copy2(args.native_kale_planner, target / "TTS/Engines/kale/RTKalePlanner.dll")
    for notice in ("SIMDe-COPYING.txt", "WABT-Apache-2.0.txt"):
        shutil.copy2(repo / "Licenses/Source/Kale-Phony" / notice,
                     target / "TTS/Engines/kale/planner/licenses" / notice)
    if args.native_ipa:
        shutil.copy2(args.native_ipa / "RTTinyTTS.dll", target / "TTS/Engines/tinytts/RTTinyTTS.dll")
    if runtime_archives:
        raise ValueError("Nicht ersetzte Laufzeitarchive: " + ", ".join(sorted(runtime_archives)))
    for src, rel in [
        (repo / "Info.json", "Info.json"),
        (args.build, "RogueTraderGermanTTS.dll"),
        *[(repo / "TTS" / n, "TTS/" + n) for n in
          ("Charakterstimmen.json", "Sprecherprofile.json", "Aussprache.json", "Aussprache_117_27_001_Modelle.json", "Ersatztexte.json")],
        (repo / "Installer" / "Restore-Hardlinks.ps1", "Restore-Hardlinks.ps1"),
        (repo / "Installer" / "Merge-Assignments.ps1", "Merge-Assignments.ps1"),
        (repo / "TTS" / "Charakterstimmen.json", "TTS/Charakterstimmen.1.0.0.json"),
        (repo / "Installer" / "README-Installation.txt", "README.txt"),
    ]:
        dest = target / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dest)
    if (target / "TTS/Shared/Other/manifest.json").is_file():
        subprocess.run([sys.executable, "-B", str(repo / "Installer/restore_shared_models.py"),
                        str(target), "--prune"], check=True)
        links = [link for link in links if (target / link["source"]).is_file()
                 and (target / link["target"]).is_file()]
    if not args.native_kale or not args.native_tiny:
        raise ValueError("Native Kale- und TinyVoca-Bibliotheken sind erforderlich.")
    for lib in ("onnxruntime.dll","onnxruntime_providers_shared.dll"):
        src=args.onnx_runtime/lib
        if src.is_file(): os.link(src,target/"TTS/Engines/bluetts"/lib)
    for engine,model,name in (("kale",args.kale_onnx,"kale.onnx"),("tinyvoca",args.tinyvoca_onnx,"tiny6.onnx")):
        folder=target/"TTS/Engines"/engine
        os.link(model,folder/name)
        for lib in ("onnxruntime.dll","onnxruntime_providers_shared.dll"):
            src=args.onnx_runtime/lib
            if src.is_file(): os.link(src,folder/lib)
    (target / "Hardlinks.json").write_text(json.dumps(links, ensure_ascii=False, indent=2), encoding="utf8")
    (target / "TTS" / "Lizenzhinweis.txt").write_text(
        "Lizenztexte der Sprachsysteme und Komponenten\n"
        "https://github.com/zuckerhutphilip-stack/RogueTraderGermanTTS/tree/v1.0.0/Licenses/Distribution\n"
        "Urheber- und Quellenhinweise in den jeweiligen Komponenten bleiben erhalten.\n", encoding="utf8")
    findings = audit(target)
    archives = [f["datei"] for f in findings if f["art"] in {"archiv", "archiv_unbekannt"}]
    if archives:
        raise ValueError("Verschachtelte Archive im Paket: " + ", ".join(archives))
    (args.output / "Nexus-Dateipruefung.json").write_text(
        json.dumps(findings, ensure_ascii=False, indent=2), encoding="utf8")
    print(f"Staging: {target}; {len(links)} Hardlinks; {len(omitted)} ausgelassene Dateien", flush=True)
    if not args.zip:
        return
    out = args.output / "Output"
    out.mkdir(exist_ok=True)
    archive = out / "RogueTraderGermanTTS_1.0.0_Manuell.zip"
    if archive.exists():
        raise SystemExit("ZIP existiert bereits.")
    files = sorted(p for p in target.rglob("*") if p.is_file())
    with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED,
                         compresslevel=1, allowZip64=True) as z:
        for i, p in enumerate(files):
            if shutil.disk_usage(out).free < RESERVE + 16 * 1024**2:
                raise RuntimeError("Speicherreserve erreicht, ZIP-Erstellung gestoppt.")
            z.write(p, p.relative_to(target.parent).as_posix())
            if i % 100 == 0:
                print(f"ZIP {i}/{len(files)} · {p.name}", flush=True)
    print(f"ZIP fertig: {archive}", flush=True)


if __name__ == "__main__":
    main()

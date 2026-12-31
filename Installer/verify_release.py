import argparse

import collections

import hashlib

import json

import os

from pathlib import Path

import re

import zipfile





def read_json(path):

    return json.loads(path.read_text(encoding="utf-8-sig"))





def sha256(data):

    return hashlib.sha256(data).hexdigest()





parser = argparse.ArgumentParser()

parser.add_argument("mod", type=Path)

parser.add_argument("--zip", type=Path)

parser.add_argument("--full-zip-test", action="store_true")

args = parser.parse_args()

mod = args.mod.resolve()

repo = Path(__file__).resolve().parents[1]

tts = mod / "TTS"

quality = (repo / "NativeVoiceQuality119.cs").read_text(encoding="utf-8-sig")

profiles_part, models_part = quality.split("RejectedModels", 1)

rejected = set(re.findall(r'"([^"]+)"', profiles_part))

rejected_models = set(re.findall(r'"([^"]+)"', models_part.split("internal static")[0]))

budget = (repo / "NativeSpeechBudget119.cs").read_text(encoding="utf-8-sig")

rejected_models.update(re.findall(r'"([^"]+)"', budget.split("internal static bool")[0]))

programs = dict(re.findall(r'\["([^"]+\.engine)"\]\s*=\s*"([^"]+)"',

                           (repo / "NativeVoiceWorker.cs").read_text(encoding="utf-8-sig")))

native_alternatives = {

    "pocket.engine": ["pocket/RTPocket.dll"],

    "pocketkokoro.engine": ["pocketkokoro/RTPocket.dll"],

    "tinyvoca.engine": ["tinyvoca/RTTinyVoca.dll", "tinyvoca/tiny6.onnx", "tinyvoca/onnxruntime.dll"],

    "reverb.engine": ["reverb/RTReverb.dll"],

    "bluetts.engine": ["bluetts/RTBlue.dll", "bluetts/blue_german.dll"],

    "scyllasband.engine": ["scyllasband/_internal/assets/scyllasband_native.dll",

                           "scyllasband/_internal/assets/libLiteRt.dll"],

    "tinytts.engine": ["tinytts/RTTinyTTS.dll"],

    "kale.engine": ["kale/RTKale.dll", "kale/kale.onnx", "kale/onnxruntime.dll", "kale/RTKalePlanner.dll", "kale/planner/assets/frontend.json", "kale/planner/assets/german.lex", "kale/planner/assets/models.safetensors", "kale/planner/vocabulary.json"],

}

errors = []

for p in mod.rglob("*"):

    if p.is_file() and p.suffix.lower() in {".exe", ".js", ".mjs", ".wasm"}:

        errors.append("Unerwünschte Laufzeitdatei: " + p.relative_to(mod).as_posix())

for rel in ("voices", "Engines/xtts", "Engines/qwen", "Engines/anna", "Shared/GGUF24_qwen",

            "Native/piper.dll", "Native/espeak-ng-data", "Engines/IpaRuntime/OrtVoiceIpa.exe"):

    if (tts / rel).exists():

        errors.append("Entferntes System noch vorhanden: " + rel)

active = {}

for profile in read_json(tts / "Sprecherprofile.json")["profiles"]:

    if profile["id"] in rejected or profile["model"] in rejected_models:

        continue

    active[profile["id"]] = profile["model"]

    for model in {profile["model"]} | {v["model"] for v in profile.get("emotion_variants", {}).values()}:

        for name in (model, model + ".json"):

            if not (tts / "voices" / name).is_file():

                errors.append("Modell fehlt: " + name)

for model, program in programs.items():

    if model in rejected_models:

        continue

    folder = tts / "Engines" / model.removesuffix(".engine")

    if not (folder / "profiles.json").exists():

        continue

    alternative = native_alternatives.get(model, [])

    has_alternative = bool(alternative) and all((tts / "Engines" / p).is_file() for p in alternative)

    if not (folder / program).is_file() and not has_alternative:

        errors.append("Programm fehlt: " + str(folder / program))

    for profile in read_json(folder / "profiles.json")["profiles"]:

        if profile["id"] in rejected or profile["model"] in rejected_models:

            continue

        if profile["id"] in active:

            errors.append("Doppeltes Profil: " + profile["id"])

        active[profile["id"]] = profile["model"]

assignments = read_json(tts / "Charakterstimmen.json")

for key, value in assignments.items():

    if value not in active:

        errors.append("Ungültige Zuordnung: " + key + " -> " + value)

for link in read_json(mod / "Hardlinks.json"):

    a, b = mod / link["source"], mod / link["target"]

    if not a.is_file() or not b.is_file() or not os.path.samefile(a, b):

        errors.append("Hardlink fehlt: " + link["target"])

version = read_json(mod / "Info.json")["Version"]

if version != "1.0.0":

    errors.append("Falsche Version: " + version)

if args.zip:

    with zipfile.ZipFile(args.zip) as z:

        infos = {i.filename: i for i in z.infolist() if not i.is_dir()}

        expected = {"RogueTraderGermanTTS/" + p.relative_to(mod).as_posix(): p.stat().st_size

                    for p in mod.rglob("*") if p.is_file()}

        if set(infos) != set(expected):

            errors.append("Dateiliste des ZIP weicht vom Staging ab.")

        for name, size in expected.items():

            if name in infos and infos[name].file_size != size:

                errors.append("Größe weicht ab: " + name)

        for name in ("Info.json", "RogueTraderGermanTTS.dll", "Merge-Assignments.ps1",

                     "Restore-Hardlinks.ps1", "TTS/Charakterstimmen.json"):

            if sha256(z.read("RogueTraderGermanTTS/" + name)) != sha256((mod / name).read_bytes()):

                errors.append("ZIP-Inhalt weicht ab: " + name)

        if args.full_zip_test:

            bad = z.testzip()

            if bad:

                errors.append("CRC-Fehler: " + bad)

print(json.dumps({"version": version, "aktive_profile": len(active),

                  "zuordnungsschluessel": len(assignments),

                  "verwendete_profile": len(set(assignments.values())),

                  "profile_pro_modell": dict(collections.Counter(active.values())),

                  "fehler": errors}, ensure_ascii=False, indent=2))

raise SystemExit(bool(errors))


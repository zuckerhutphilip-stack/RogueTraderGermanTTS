"""Inventory installed profiles and create resumable production-runner cases."""
import argparse
import collections
import json
from pathlib import Path

SENTENCES = {
    "short": "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!",
    "medium": "Der Techpriester prüfte den Plasmareaktor, während der Navigator auf das Signal von der Schiffsbrücke wartete.",
    "long": "Während der Freihändler die düsteren Korridore des imperialen Raumschiffs durchschritt, warnte ihn der Navigator vor den unberechenbaren Strömungen des Warp und dem gefährlichen Einfluss der verderbten Mächte des Chaos.",
    "question": "Habt Ihr das Signal empfangen? Bereitet die Mannschaft vor, bevor wir den Orbit verlassen!",
    "numbers": "Um 03:45 Uhr meldete Techpriester Voss drei Schäden am Mark-IV-Servitor. Was bedeutet das für den Omnissiah?",
}

def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tts", type=Path, required=True)
    p.add_argument("--out", type=Path, required=True)
    args = p.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    sources = [args.tts / "Sprecherprofile.json", *sorted((args.tts / "Engines").glob("*/profiles.json"))]
    profiles = []
    seen = set()
    for source in sources:
        for item in load(source)["profiles"]:
            if item["id"] in seen:
                raise ValueError("Duplicate ID: " + item["id"])
            seen.add(item["id"])
            variants = item.get("emotion_variants") or {}
            profiles.append(dict(id=item["id"], model=item.get("model"), speaker_id=item.get("speaker_id"),
                                 source=str(source.relative_to(args.tts)), variants=list(variants),
                                 gender_hint=item.get("gender_hint", "unknown")))
    counts = collections.Counter(x["model"] for x in profiles)
    summary = dict(profiles=len(profiles), models=dict(counts),
                   profiles_with_variants=sum(bool(x["variants"]) for x in profiles),
                   variants=sum(len(x["variants"]) for x in profiles),
                   warning="IDs and variants are metadata, not verified distinct speakers or emotions.")
    (args.out / "inventory.json").write_text(json.dumps(profiles, ensure_ascii=False, indent=2), encoding="utf-8")
    (args.out / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    # Probe one voice per model first, then group work by model to reduce reloads.
    with (args.out / "cases.jsonl").open("w", encoding="utf-8") as f:
        groups = collections.defaultdict(list)
        for profile in profiles:
            groups[profile["model"]].append(profile)
        def write_base(profile, sentence, text):
            row = dict(key=profile["id"] + "|neutral|" + sentence, profile=profile["id"],
                       emotion="neutral", sentence=sentence, text=text)
            f.write(json.dumps(row, ensure_ascii=False) + "\n")
        for group in groups.values():
            write_base(group[0], "short", SENTENCES["short"])
        for group in groups.values():
            for sentence, text in SENTENCES.items():
                for profile in group:
                    if sentence == "short" and profile is group[0]:
                        continue
                    write_base(profile, sentence, text)
        # Cover every base voice before potentially thousands of style variants.
        for group in groups.values():
            for profile in group:
                for emotion in profile["variants"]:
                    row = dict(key=profile["id"] + "|style:" + emotion + "|short", profile=profile["id"],
                               emotion=emotion, sentence="short", text=SENTENCES["short"])
                    f.write(json.dumps(row, ensure_ascii=False) + "\n")
    print(json.dumps(summary, ensure_ascii=False))

if __name__ == "__main__":
    main()

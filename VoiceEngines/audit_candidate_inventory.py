"""Expand the staged candidate profiles into the common text set."""
import argparse
import json
from pathlib import Path
from audit_inventory import SENTENCES

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--stage", type=Path, required=True)
    args = p.parse_args()
    profiles = []
    for path in sorted((args.stage / "Runtime" / "Engines").glob("*/bridge.json")):
        rows = json.loads((path.parent / "profiles.json").read_text(encoding="utf-8-sig"))["profiles"]
        profiles.extend(dict(id=r["id"],model=r["model"],variants=[],gender_hint="unknown") for r in rows)
    if not profiles:
        raise ValueError("No staged candidates")
    out = args.stage / "Inventory"
    out.mkdir(exist_ok=True)
    (out / "inventory.json").write_text(json.dumps(profiles,ensure_ascii=False,indent=2),encoding="utf-8")
    with (out / "cases.jsonl").open("w",encoding="utf-8") as f:
        for sentence,text in SENTENCES.items():
            for profile in profiles:
                row = dict(key=profile["id"]+"|neutral|"+sentence,profile=profile["id"],
                           emotion="neutral",sentence=sentence,text=text)
                f.write(json.dumps(row,ensure_ascii=False)+"\n")
    print("Candidate profiles:",len(profiles),"cases:",len(profiles)*len(SENTENCES))

if __name__ == "__main__":
    main()

"""Prepare short, resumable warm-start checks for uncertain slow engines."""
import argparse
import json
from pathlib import Path
from audit_report import lines

p=argparse.ArgumentParser()
p.add_argument("--root",type=Path,required=True)
args=p.parse_args()
root=args.root
profiles=json.loads((root/"Inventory-v4/inventory.json").read_text(encoding="utf-8-sig"))
model={x["id"]:x["model"] for x in profiles}
results=lines(root/"Results/results.jsonl")
suspect={model[r["profile"]] for r in results if r.get("ok") and
         r["first_chunk_seconds"]>2 and model[r["profile"]].endswith(".engine")}
suspect.discard("bark.engine")  # Already repeatedly measured far beyond the budget.
cases=lines(root/"Inventory-v4/cases.jsonl")
output=[]
for m in sorted(suspect):
    options=[c for c in cases if model.get(c["profile"])==m and c["emotion"]=="neutral"]
    if not options:continue
    profile=options[0]["profile"]
    by_sentence={c["sentence"]:c for c in options if c["profile"]==profile}
    for sentence in ("short","question","medium","long"):
        if sentence in by_sentence:output.append(by_sentence[sentence])
out=root/"Experimental/latency-recheck-cases.jsonl"
out.write_text("".join(json.dumps(c,ensure_ascii=False)+"\n" for c in output),encoding="utf-8")
cpu={"akinvox.engine","anna.engine","css.engine","kani.engine",
     "mailabs.engine","martin.engine","pocket.engine","pocketkokoro.engine",
     "tinytts.engine","tinyvoca.engine","victoria.engine"}
cpu_cases=[c for c in output if model[c["profile"]] in cpu]
(root/"Experimental/latency-recheck-cpu.jsonl").write_text(
    "".join(json.dumps(c,ensure_ascii=False)+"\n" for c in cpu_cases),encoding="utf-8")
print(f"{len(suspect)} engines, {len(output)} cases: {out}")

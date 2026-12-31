"""Prepare all original cases in model order, preserving their original keys."""
import argparse
import json
from pathlib import Path
from audit_report import lines

p=argparse.ArgumentParser()
p.add_argument("--root",type=Path,required=True)
args=p.parse_args()
root=args.root
profiles=json.loads((root/"Inventory-v4/inventory.json").read_text(encoding="utf-8-sig"))
models={p["id"]:p["model"] for p in profiles}
gpu={"orpheus.engine","orpheussynth.engine","qwen.engine","bark.engine","voxtral.engine",
     "zonos.engine","parler.engine","kugel.engine","reverb.engine","moss.engine",
     "humaneness.engine","xtts.engine"}
cases=lines(root/"Inventory-v4/cases.jsonl")
assert len(cases)==len({c["key"] for c in cases}) and len(models)==702
for c in cases:
    c["audit_model"]=models[c["profile"]]
    c["audit_gpu"]=c["audit_model"] in gpu
cases.sort(key=lambda c:(c["audit_gpu"],c["audit_model"],c["profile"],c["emotion"],c["sentence"]))
out=root/"FullAudit"
out.mkdir(exist_ok=True)
(out/"cases.jsonl").write_text("".join(json.dumps(c,ensure_ascii=False)+"\n" for c in cases),encoding="utf-8")
print(f"Prepared {len(cases)} cases for {len(models)} profiles")

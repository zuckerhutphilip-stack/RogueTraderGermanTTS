"""Prepare neutral checks for remaining profiles; the large MLS set was already tested."""
import argparse
import json
import re
from pathlib import Path
from audit_report import lines

p=argparse.ArgumentParser()
p.add_argument("--root",type=Path,required=True)
args=p.parse_args()
root=args.root
repo=Path(__file__).resolve().parents[1]
banned=set(re.findall(r'"([a-z0-9]+\.engine)"',(repo/"NativeSpeechBudget119.cs").read_text(encoding="utf-8-sig")))
profiles=json.loads((root/"Inventory-v4/inventory.json").read_text(encoding="utf-8-sig"))
keep={p["id"] for p in profiles if p["model"] not in banned and p["model"]!="de_DE-mls-medium.onnx"}
cases=[c for c in lines(root/"Inventory-v4/cases.jsonl") if c["profile"] in keep and c["emotion"]=="neutral"]
(root/"Experimental/budget-remaining-cases.jsonl").write_text(
    "".join(json.dumps(c,ensure_ascii=False)+"\n" for c in cases),encoding="utf-8")
print(f"{len(keep)} profiles, {len(cases)} cases")

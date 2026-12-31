"""Summarize warm-start evidence without treating untested engines as passed."""
import argparse
import csv
import json
import statistics
from audit_report import lines
from pathlib import Path

p=argparse.ArgumentParser()
p.add_argument("--root",type=Path,required=True)
args=p.parse_args()
root=args.root
profiles=json.loads((root/"Inventory-v4/inventory.json").read_text(encoding="utf-8-sig"))
models={p["id"]:p["model"] for p in profiles}
cases={r["key"]:r for r in lines(root/"Experimental/latency-recheck-cases.jsonl")}
results={r["key"]:r for r in lines(root/"Experimental/LatencyRecheck/results.jsonl")}
results.update({r["key"]:r for r in lines(root/"Experimental/LatencyRecheckCpu/results.jsonl")})
groups={}
for key,case in cases.items():
    groups.setdefault(models[case["profile"]],[]).append((case,results.get(key)))
with (root/"Experimental/latency-recheck-summary.csv").open("w",encoding="utf-8-sig",newline="") as f:
    w=csv.writer(f,delimiter=";")
    w.writerow(["Modell","Warmmessungen","Über 2 s","Median Start s","Maximum Start s","RTF","Einstufung"])
    for model,entries in sorted(groups.items()):
        warm=[r for c,r in entries if c["sentence"]!="short" and r and r.get("ok")]
        times=[r["first_chunk_seconds"] for r in warm]
        count=sum(t>2 for t in times)
        rtf=sum(r["seconds"] for r in warm)/sum(r["audio_seconds"] for r in warm) if warm else 0
        status=("wiederholt über 2 s" if count>=2 else "über 2 s" if count else
                "keine Überschreitung gemessen" if len(times)>=3 else "weiter prüfen")
        w.writerow([model,len(times),count,round(statistics.median(times),2) if times else "",
                    round(max(times),2) if times else "",round(rtf,2),status])
print(f"{len(results)} of {len(cases)} cases recorded")

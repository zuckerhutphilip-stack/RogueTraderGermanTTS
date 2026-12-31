"""Summarize measured startup violations and the reversible exclusion list."""
import argparse
import csv
import html
import json
import re
from collections import defaultdict
from pathlib import Path
from audit_report import lines

p=argparse.ArgumentParser()
p.add_argument("--root",type=Path,required=True)
args=p.parse_args()
root=args.root
repo=Path(__file__).resolve().parents[1]
banned=set(re.findall(r'"([^"\n]+\.(?:engine|onnx))"',(repo/"NativeSpeechBudget119.cs").read_text(encoding="utf-8-sig")))
profiles=json.loads((root/"Inventory-v4/inventory.json").read_text(encoding="utf-8-sig"))
model={x["id"]:x["model"] for x in profiles}
counts=defaultdict(int)
for x in profiles:counts[x["model"]]+=1
measurements=defaultdict(dict)
for source in ("Results", "Experimental/LatencyRecheck", "Experimental/LatencyRecheckCpu", "Experimental/BudgetRemaining"):
    for r in lines(root/source/"results.jsonl"):
        if r.get("ok") and r["profile"] in model:
            measurements[model[r["profile"]]][(source,r["key"])]=r["first_chunk_seconds"]
rows=[]
for m in sorted(banned):
    values=list(measurements[m].values())
    rows.append((m,counts[m],len(values),sum(v>2 for v in values),round(max(values),2) if values else ""))
out=root/"Experimental"
with (out/"zeitbudget-ausschluss.csv").open("w",encoding="utf-8-sig",newline="") as f:
    w=csv.writer(f,delimiter=";")
    w.writerow(["Modell","Profile","Messungen","Über 2 s","Maximaler Start s"])
    w.writerows(rows)
bars=[]
for m,n,total,over,maximum in sorted(rows,key=lambda x:float(x[4] or 0),reverse=True)[:10]:
    width=min(100,float(maximum or 0)/max(float(r[4] or 0) for r in rows)*100)
    bars.append(f'<div class="barrow"><span>{html.escape(m)}</span><div class="track"><i style="width:{width:.1f}%"></i></div><b>{maximum} s</b></div>')
table="".join("<tr>"+"".join("<td>"+html.escape(str(v))+"</td>" for v in row)+"</tr>" for row in rows)
page="""<!doctype html><html lang="de"><meta charset="utf-8"><title>Zeitbudget</title>
<style>body{font:16px system-ui;max-width:980px;margin:32px auto;padding:0 16px;color:#213043}table{border-collapse:collapse;width:100%}td,th{padding:7px;border-bottom:1px solid #ddd;text-align:left}.barrow{display:grid;grid-template-columns:180px 1fr 85px;gap:12px;align-items:center;margin:8px 0}.track{background:#eee;height:14px}.track i{display:block;background:#b44545;height:100%}</style>
<h1>Vorgeschlagene Ausschlüsse</h1><p>Die Auswahl wurde nach Überprüfung der Kaltstartmessungen eingegrenzt. Der überarbeitete Build ist noch nicht installiert. Maßstab ist ein beobachteter Sprachbeginn innerhalb von zwei Sekunden bei laufendem Spiel. Die Messung umfasst Verarbeitung und gegebenenfalls Modellstart. Ein einzelner Kaltstart kann eine Überschreitung erklären. Das ist keine Aussage über jede mögliche zukünftige Optimierung.</p>
<h2>Größte gemessene Startzeiten</h2>"""+"".join(bars)+"""<h2>Messwerte je Modell</h2><table><thead><tr><th>Modell</th><th>Profile</th><th>Messungen</th><th>Über 2 s</th><th>Maximum</th></tr></thead><tbody>"""+table+"</tbody></table><p>Die Messungen sind unterschiedlich umfangreich. Wiederholungen aus verschiedenen Testläufen sind enthalten. Die tatsächliche Wiedergabe im Spiel wurde nicht gemessen.</p></html>"
(out/"zeitbudget-ausschluss.html").write_text(page,encoding="utf-8")
print(f"{len(rows)} models, {sum(r[1] for r in rows)} profiles")

"""Refresh the linked report while synthesis and optional ASR progress."""
import argparse
import json
import os
import subprocess
import sys
from collections import defaultdict
from pathlib import Path
from audit_report import lines

p=argparse.ArgumentParser()
p.add_argument("--root",type=Path,required=True)
args=p.parse_args()
root=args.root
results=root/"Results"
subprocess.run([sys.executable,str(Path(__file__).with_name("audit_report.py")),
                "--inventory",str(root/"Inventory-v4"),"--results",str(results)],
               check=True,stdout=subprocess.DEVNULL,env=dict(os.environ,PYTHONDONTWRITEBYTECODE="1"))
cases=lines(root/"Inventory-v4/cases.jsonl")
expected=defaultdict(set)
for c in cases:expected[c["profile"]].add(c["key"])
latest={r["key"]:r for r in lines(results/"results.jsonl")}
good={k for k,r in latest.items() if r.get("ok")}
complete=sum(keys<=good for keys in expected.values())
started=sum(bool(keys&good) for keys in expected.values())
transcripts=len({r["key"] for r in lines(results/"transcripts.jsonl")})
state_path=root/"FullAudit/state.json"
state=json.loads(state_path.read_text(encoding="utf-8")) if state_path.exists() else {}
current_path=root/"FullAudit/current.json"
try:current=json.loads(current_path.read_text(encoding="utf-8-sig")) if current_path.exists() else {}
except json.JSONDecodeError:current={}
idle=sum(r.get("game_running") is False for r in latest.values() if r.get("ok"))
import html
banner=f'''<section style="padding:16px;background:#e8f4ef;border-radius:10px;margin:12px 0">
<strong>Fortsetzung aller 702 Profile</strong><p>Phase {html.escape(state.get('phase','Vorbereitung'))} ·
{complete} Profile vollständig · {started} mit mindestens einem Ergebnis · {transcripts} Wortprüfungen.</p>
<p>{idle} neue Fälle wurden ohne laufendes Spiel erzeugt. Diese Zeiten sind für die Spielbelastung gesondert zu betrachten.</p>
<p>{html.escape(state.get('detail',''))}</p>
<p>Aktueller Fall <code>{html.escape(current.get('key','—'))}</code></p></section>'''
page=(results/"bericht.html").read_text(encoding="utf-8")
page=page.replace("<h1>Sprachprüfung</h1>","<h1>Sprachprüfung</h1>"+banner)
page=page.replace("bei parallel laufendem Spiel", "mit getrennt erfasstem Spielstatus")
candidate_dir=root/"Experimental/Inventory"
pilot_dir=root/"Experimental/PilotResults"
if (candidate_dir/"inventory.json").exists():
    candidates=json.loads((candidate_dir/"inventory.json").read_text(encoding="utf-8-sig"))
    pilot={r["key"]:r for r in lines(pilot_dir/"results.jsonl")}
    candidate_cases=lines(candidate_dir/"cases.jsonl")
    groups=defaultdict(list)
    model_by_id={p["id"]:p["model"] for p in candidates}
    for c in candidate_cases:groups[model_by_id[c["profile"]]].append(c)
    rows=[]
    for model,entries in sorted(groups.items()):
        profiles=len({c["profile"] for c in entries})
        passed=sum(bool(pilot.get(c["key"],{}).get("ok")) for c in entries)
        rows.append(f"<tr><td>{html.escape(model)}</td><td>{profiles}</td><td>{passed} / {len(entries)}</td></tr>")
    section=f'''<section style="padding:16px;background:#eef2fa;border-radius:10px;margin:12px 0">
    <h2>Zusätzliche, noch nicht installierte Kandidaten</h2>
    <p>{len(candidates)} separat vorbereitete Profile in {len(groups)} Systemen. Die Pilotprüfung umfasst neutrale Sätze. Sie zählt getrennt von den 702 installierten Profilen und bestätigt keine vollständige Emotionsprüfung.</p>
    <table><thead><tr><th>System</th><th>Profile</th><th>Erfolgreiche Pilotfälle</th></tr></thead><tbody>{''.join(rows)}</tbody></table>
    <p><a href="../Experimental/PilotResults/bericht.html">Separater Kandidatenbericht</a></p>
    <p>sanoTTS und Audio8 wurden auf Wunsch gestrichen.</p></section>'''
    page=page.replace("<h1>Sprachprüfung</h1>","<h1>Sprachprüfung</h1>"+section)
new=root/"Experimental/NewSystems"
if new.exists():
    rows=[]
    for name in ('kittentts','omnivoice','voxcpm','bluetts','libra-tts','ming'):
        probe=new/'Probes'/name/'result.json'
        data=json.loads(probe.read_text(encoding='utf-8-sig')) if probe.exists() else {}
        status=('Deutsche WAV erzeugt' if data.get('ok') else data.get('error','Noch kein Ergebnis'))
        rows.append(f"<tr><td>{name}</td><td>{html.escape(status)}</td></tr>")
    section=f'''<section style="padding:16px;background:#fff5e3;border-radius:10px;margin:12px 0">
    <h2>Weitere lokale Kandidaten</h2><p>Erste WAV-Prüfung. Die vollständige Mod-Anbindung und Geschwindigkeitsprüfung folgen gesondert.</p>
    <table><thead><tr><th>System</th><th>Stand</th></tr></thead><tbody>{''.join(rows)}</tbody></table>
    <p>Audio8 wurde wegen der ausschließlichen Referenzklonung ausgeschlossen.</p></section>'''
    page=page.replace("<h1>Sprachprüfung</h1>","<h1>Sprachprüfung</h1>"+section)
(results/"bericht.html").write_text(page,encoding="utf-8")

"""Resume the complete local speech audit and refresh its report."""
import argparse
import json
import os
import subprocess
import sys
import threading
import time
from pathlib import Path
from audit_report import lines

p=argparse.ArgumentParser()
for name in ('root','repo','runner','game-managed','dll','asr-tools','asr-model'):
    p.add_argument('--'+name,type=Path,required=True)
a=p.parse_args()
work=a.root/'FullAudit'
results=a.root/'Results'
runtime=a.root/'Runtime'
cases=work/'cases.jsonl'
here=Path(__file__).resolve().parent
env=dict(os.environ,PYTHONDONTWRITEBYTECODE='1',DOTNET_CLI_TELEMETRY_OPTOUT='1',
         RT_FULL_AUDIT_CURRENT=str(work/'current.json'))
stop=threading.Event()
lock=threading.Lock()
def state(phase,detail):
    with lock:
        tmp=work/'state.tmp'
        tmp.write_text(json.dumps(dict(phase=phase,detail=detail),ensure_ascii=False),encoding='utf-8')
        tmp.replace(work/'state.json')
def report():
    try:
        subprocess.run([sys.executable,str(here/'full_audit_report.py'),'--root',str(a.root)],
                       env=env,check=True,stdout=subprocess.DEVNULL)
    except Exception as exc:
        print('Report error:',exc,flush=True)
def refresh():
    while not stop.wait(30):
        report()
def game_running():
    import psutil
    return any((p.info['name'] or '').lower()=='wh40krt.exe' for p in psutil.process_iter(['name']))
def remaining():
    counts={}
    good=set()
    for r in lines(results/'results.jsonl'):
        if r['ok']:good.add(r['key'])
        else:counts[r['key']]=counts.get(r['key'],0)+1
    return sum(c['key'] not in good and counts.get(c['key'],0)<2 for c in lines(cases))

state('Spracherzeugung','Alle Profile bleiben erhalten. Bereits erfolgreiche Fälle werden übersprungen.')
report()
thread=threading.Thread(target=refresh,daemon=True)
thread.start()
try:
    while True:
        before=remaining()
        if not before:break
        cmd=['dotnet',str(a.runner),str(a.repo),str(runtime),str(a.game_managed),str(a.dll),
             str(cases),str(results),'1440']
        code=subprocess.run(cmd,env=env).returncode
        after=remaining()
        print('Runner exit',code,'remaining',after,flush=True)
        if code==75:
            state('Wartet auf GPU','Die Prüfung setzt bei ausreichend freiem Grafikspeicher automatisch fort.')
            time.sleep(60)
        elif code==77:
            state('Wartet auf Speicherplatz','Die Prüfung schützt die 10-GB-Reserve auf dem Laufwerk.')
            time.sleep(120)
        elif code in (0,1) and after<before:
            state('Spracherzeugung','Weitere Fälle werden geprüft. Die Mod bleibt unverändert.')
        else:
            state('Technischer Fehler',f'Prüfprogramm beendet mit Code {code}. Details im Prüfprotokoll.')
            raise RuntimeError(f'No progress, exit {code}')
        state('Spracherzeugung','Weitere Fälle werden geprüft. Die Mod bleibt unverändert.') if code in (0,1) else None
    while game_running():
        state('Wartet auf Wortprüfung','Die Sprachaufnahmen sind erstellt. Wortprüfung startet nach Spielende.')
        time.sleep(60)
    asr_env=dict(env,HF_HUB_OFFLINE='1',OMP_NUM_THREADS='2',OPENBLAS_NUM_THREADS='2',
                 PYTHONPATH=str(a.asr_tools)+os.pathsep+os.environ.get('PYTHONPATH',''))
    while True:
        if game_running():
            state('Wortprüfung pausiert','Fortsetzung nach Spielende.')
            time.sleep(60)
            continue
        state('Wortprüfung','Lokale automatische Worterkennung liefert Hinweise zur Verständlichkeit.')
        before=len(lines(results/'transcripts.jsonl'))
        code=subprocess.run([sys.executable,str(here/'audit_analyze.py'),'--cases',
            str(a.root/'Inventory-v4/cases.jsonl'),'--results',str(results),'--model',
            str(a.asr_model),'--stop-on-game'],env=asr_env).returncode
        after=len(lines(results/'transcripts.jsonl'))
        good={r['key'] for r in lines(results/'results.jsonl') if r['ok']}
        checked={r['key'] for r in lines(results/'transcripts.jsonl')}
        if good<=checked:break
        if code or (after==before and not game_running()):
            state('Wortprüfung unvollständig','Die Worterkennung konnte nicht alle Fälle prüfen. Siehe Protokoll.')
            break
    else:raise AssertionError()
    if good<=checked:
        state('Prüfung abgeschlossen','Alle erzeugten Aufnahmen wurden automatisch auf Wörter geprüft. Fehlerfälle bleiben im Bericht sichtbar.')
finally:
    stop.set()
    thread.join(timeout=60)
    report()

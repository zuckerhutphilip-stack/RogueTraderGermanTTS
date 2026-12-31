"""Continue word screening after synthesis even if the game stays open."""
import argparse
import json
import os
import subprocess
import sys
import time
from pathlib import Path
import psutil
from audit_report import lines

p=argparse.ArgumentParser()
for name in ('root','asr-tools','asr-model'):
    p.add_argument('--'+name,type=Path,required=True)
p.add_argument('--supervisor-pid',type=int,required=True)
a=p.parse_args()
work=a.root/'FullAudit'
results=a.root/'Results'
here=Path(__file__).resolve().parent
env=dict(os.environ,PYTHONDONTWRITEBYTECODE='1',HF_HUB_OFFLINE='1',OMP_NUM_THREADS='2',
         OPENBLAS_NUM_THREADS='2',PYTHONPATH=str(a.asr_tools)+os.pathsep+os.environ.get('PYTHONPATH',''))
def state(phase,detail):
    tmp=work/'finish-state.tmp'
    tmp.write_text(json.dumps(dict(phase=phase,detail=detail),ensure_ascii=False),encoding='utf-8')
    tmp.replace(work/'state.json')
def report():
    subprocess.run([sys.executable,str(here/'full_audit_report.py'),'--root',str(a.root)],
                   env=env,check=True,stdout=subprocess.DEVNULL)

while True:
    try:
        parent=psutil.Process(a.supervisor_pid)
        if not any('run_full_audit.py' in s for s in parent.cmdline()):
            raise RuntimeError('Supervisor PID changed')
    except psutil.NoSuchProcess:
        sys.exit(0)  # Original supervisor already finished.
    status=json.loads((work/'state.json').read_text(encoding='utf-8'))
    if status['phase']=='Wartet auf Wortprüfung':
        # The synthesis subprocess has exited before this phase is entered.
        parent.terminate()
        parent.wait(timeout=15)
        break
    time.sleep(10)

state('Wortprüfung bei laufendem Spiel','Die Aufnahmen sind erstellt. Die lokale Wortprüfung läuft mit zwei CPU-Threads.')
report()
cmd=[sys.executable,str(here/'audit_analyze.py'),'--cases',str(a.root/'Inventory-v4/cases.jsonl'),
     '--results',str(results),'--model',str(a.asr_model)]
child=subprocess.Popen(cmd,env=env,creationflags=getattr(subprocess,'BELOW_NORMAL_PRIORITY_CLASS',0))
while child.poll() is None:
    time.sleep(30)
    report()
good={r['key'] for r in lines(results/'results.jsonl') if r['ok']}
checked={r['key'] for r in lines(results/'transcripts.jsonl')}
if child.returncode==0 and good<=checked:
    state('Prüfung abgeschlossen','Alle erzeugten Aufnahmen wurden automatisch auf Wörter geprüft. Fehlerfälle bleiben sichtbar.')
else:
    state('Wortprüfung unvollständig',f'{len(good-checked)} Aufnahmen ohne Wortprüfung. Details im Protokoll.')
report()

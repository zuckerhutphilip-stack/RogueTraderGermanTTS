"""Resume the staged new-system audit without changing the installed mod."""
import argparse, json, os, shutil, subprocess, sys, threading, time
from pathlib import Path
from audit_report import lines, percentile

p=argparse.ArgumentParser()
for n in ('root','audit','repo','game','runner','asr-tools','asr-model'):p.add_argument('--'+n,type=Path,required=True)
a=p.parse_args()
root=a.root; here=Path(__file__).resolve().parent
env=dict(os.environ,PYTHONDONTWRITEBYTECODE='1',HF_HUB_OFFLINE='1',OMP_NUM_THREADS='2',OPENBLAS_NUM_THREADS='2')
for n in ('KITTENTTS','OMNIVOICE','VOXCPM','BLUETTS','LIBRA_TTS','MING'):env[n+'_THREADS']='2'
dll=root/'ModBuild/bin/Release/netstandard2.1/RogueTraderGermanTTS.dll'
def state(phase,detail):
    t=root/'state.tmp'
    t.write_text(json.dumps(dict(phase=phase,detail=detail),ensure_ascii=False),encoding='utf-8')
    t.replace(root/'state.json')
def report():
    try:subprocess.run([sys.executable,str(here/'new_systems_report.py'),'--root',str(root)],env=env,check=True)
    except Exception as e:print('Report:',e,flush=True)
done=threading.Event()
def refresh():
    while not done.wait(30):report()
def run_cases(cases,out,phase):
    out.mkdir(exist_ok=True)
    cmd=['dotnet',str(a.runner),str(a.repo),str(root/'Runtime'),str(a.game),str(dll),str(cases),str(out),'1440']
    stalls=0; previous=-1
    while True:
        state(phase,'Separate Test-Mod. Die installierte Mod bleibt unverändert.')
        code=subprocess.run(cmd,env=env).returncode
        count=len(lines(out/'results.jsonl'))
        print(phase,'exit',code,'attempts',count,'free GiB',round(shutil.disk_usage(root).free/1024**3,2),flush=True)
        if code in (0,1):return
        if code==77:
            stalls=stalls+1 if count==previous else 0
            previous=count
            state('Wartet auf Speicherplatz','10-GiB-Reserve wird geschützt. Automatische Fortsetzung.')
            if stalls>=20:raise RuntimeError('Speicherreserve wiederholt unterschritten')
            time.sleep(60);continue
        if code==75:
            time.sleep(60);continue
        raise RuntimeError(f'Prüfprogramm beendet: {code}')
state('Anbindungsprüfung','Kurze Testfälle durchlaufen die linguistische Verarbeitung.')
report()
th=threading.Thread(target=refresh,daemon=True);th.start()
try:
    run_cases(root/'Inventory/smoke-short.jsonl',root/'SmokeLongResults','Anbindungsprüfung')
    smoke={r['key']:r for r in lines(root/'SmokeLongResults/results.jsonl')}
    allcases=lines(root/'Inventory/cases.jsonl')
    eligible={r['model'] for r in smoke.values() if r.get('ok')}
    selected=[c for c in allcases if c['audit_model'] in eligible]
    path=root/'Inventory/eligible.jsonl'
    path.write_text(''.join(json.dumps(c,ensure_ascii=False)+'\n' for c in selected),encoding='utf-8')
    if selected:run_cases(path,root/'Results','Sprachprüfung')
    state('Wortprüfung bei laufendem Spiel','Lokale automatische Wortprüfung mit zwei CPU-Threads.')
    report()
    asr=dict(env,PYTHONPATH=str(a.asr_tools)+os.pathsep+os.environ.get('PYTHONPATH',''))
    if selected:
        subprocess.run([sys.executable,str(here/'audit_analyze.py'),'--cases',str(path),
                        '--results',str(root/'Results'),'--model',str(a.asr_model)],env=asr,check=True,
                       creationflags=getattr(subprocess,'BELOW_NORMAL_PRIORITY_CLASS',0))
    state('Prüfung abgeschlossen','Technische Fälle und Worterkennung abgeschlossen. Stile und Hörqualität sind gesondert zu prüfen.')
except Exception as exc:
    state('Prüfung unterbrochen',str(exc))
    raise
finally:
    done.set();th.join(timeout=60);report()

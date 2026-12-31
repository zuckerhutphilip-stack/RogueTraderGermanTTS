"""Run German smoke tests through staged Windows add-ons."""
import argparse, json, os, queue, shutil, subprocess, threading, time
from pathlib import Path
from audit_inventory import SENTENCES
from fetch_subtitld_candidates import NAMES

p=argparse.ArgumentParser()
p.add_argument('--root',type=Path,required=True)
p.add_argument('--reference',type=Path,required=True)
p.add_argument('--only',choices=NAMES)
a=p.parse_args()
cache=a.root/'Models'; cache.mkdir(exist_ok=True)
out=a.root/'Probes'; out.mkdir(exist_ok=True)
for name in ((a.only,) if a.only else tuple(n for n in NAMES if n != 'audio8')):
    dest=out/name; dest.mkdir(exist_ok=True)
    result=dest/'result.json'
    if result.exists() and json.loads(result.read_text(encoding='utf-8')).get('ok'):continue
    stage=a.root/name
    m=json.loads((stage/'staged.json').read_text(encoding='utf-8'))['manifest']
    voices=[v for v in m['voices'] if v.get('language')=='de' and not v.get('requires')]
    if not voices:voices=[v for v in m['voices'] if v.get('language')=='*' and not v.get('requires') and 'described' not in v['id']]
    if not voices:voices=[v for v in m['voices'] if v.get('requires')]
    voice=voices[0]
    exe=stage/m['executable']
    if not exe.exists():exe=exe.with_suffix('.exe')
    if not exe.exists():raise FileNotFoundError(exe)
    cached=(cache/name).exists() and any((cache/name).rglob('.verified'))
    if shutil.disk_usage(a.root).free < 10*1024**3+(0 if cached else int(m.get('disk_required_mb',0))*1024**2):
        print(name,'SKIPPED: insufficient space for reserve',flush=True);continue
    env=dict(os.environ,SUBTITLD_MODELS_DIR=str(cache.resolve()),SUBTITLD_TEMP_DIR=str(dest.resolve()),
             HF_HUB_DISABLE_TELEMETRY='1',OMP_NUM_THREADS='2')
    for prefix in ('KITTENTTS','OMNIVOICE','VOXCPM','AUDIO8','BLUETTS','LIBRA_TTS','MING'):
        env[prefix+'_THREADS']='2'
    proc=None; start=time.monotonic(); row=dict(system=name,voice=voice['id'],ok=False)
    try:
        with (dest/'stderr.log').open('w',encoding='utf-8') as err:
            proc=subprocess.Popen([str(exe.resolve())],stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=err,
                                  text=True,encoding='utf-8',env=env,cwd=dest)
            messages=queue.Queue()
            def read_frames():
                for line in proc.stdout:messages.put(line)
                messages.put(None)
            threading.Thread(target=read_frames,daemon=True).start()
            sent=False
            while True:
                if time.monotonic()-start>1800:raise TimeoutError('30-minute limit')
                if shutil.disk_usage(a.root).free<10*1024**3+128*1024**2:raise OSError('10 GiB reserve reached')
                try:line=messages.get(timeout=2)
                except queue.Empty:continue
                if line is None:raise EOFError('Add-on stopped')
                frame=json.loads(line)
                if frame.get('type') in ('hello','ready') and not sent:
                    params=dict(text=SENTENCES['short'],voice=voice['id'],language='de',seed=5,
                                output_path=str((dest/'probe.wav').resolve()))
                    if voice.get('requires'):
                        params.update(voice_ref_audio=str(a.reference.resolve()),voice_ref_text=SENTENCES['short'])
                    proc.stdin.write(json.dumps(dict(id='probe',type='tts.synthesize',params=params))+'\n');proc.stdin.flush()
                    sent=True;row['ready_seconds']=time.monotonic()-start
                elif frame.get('id')=='probe' and frame.get('type')=='error':
                    raise RuntimeError(str(frame))
                elif frame.get('id')=='probe' and frame.get('type')=='result':
                    if not (dest/'probe.wav').exists() or (dest/'probe.wav').stat().st_size<=44:raise ValueError('Missing WAV')
                    row.update(ok=True,seconds=time.monotonic()-start,bytes=(dest/'probe.wav').stat().st_size)
                    break
    except Exception as exc:row.update(error=str(exc),seconds=time.monotonic()-start)
    finally:
        if proc and proc.poll() is None:
            proc.terminate()
            try:proc.wait(timeout=10)
            except subprocess.TimeoutExpired:proc.kill();proc.wait()
    result.write_text(json.dumps(row,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(row,ensure_ascii=False),flush=True)




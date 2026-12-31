"""Build a standalone offline listening list for WAV files rendered with Audition.cs.txt."""
import csv,hashlib,json,sys,wave,collections
from pathlib import Path
src=Path(sys.argv[1]).resolve()
tts=Path(sys.argv[2]).resolve()
root=Path(__file__).parent
packs={'Piper':'Piper','tinyvoca':'TinyVoca','tinytts':'Tiny-TTS','pocketkokoro':'Pocket · Kokoro',
 'pocket':'Pocket','xtts':'XTTS v2','bark':'Bark','qwen':'Qwen3','kugel':'KugelAudio','mio':'MIO',
 'orpheus':'Orpheus Natural','orpheussynth':'Orpheus Synthetic','zonos':'ZONOS3 Mini','voxtral':'Voxtral',
 'css':'CSS10','kani':'Kani','phonon':'Phonon',
 'reverb':'Reverb','parler':'Parler','moss':'MOSS','humaneness':'Humaneness','mailabs':'M-AILABS',
 'akinvox':'AkinVox','kale':'Kale Nano'}
installed={}
for p in [tts/'Sprecherprofile.json',*sorted((tts/'Engines').glob('*/profiles.json'))]:
    key=p.parent.name if p.name=='profiles.json' else 'Piper'
    for v in json.loads(p.read_bytes())['profiles']:
        assert v['id'] not in installed
        installed[v['id']]=packs.get(key,key.capitalize())
paths={}
for f in sorted(src.glob('*.tsv')):
    for line in f.read_text('utf-8-sig').splitlines():
        num,pid=line.split('\t')
        i=int(num)
        if i in paths and paths[i]!=pid:raise ValueError((num,pid))
        paths[i]=pid
data=[]
ids=set()
hashes=collections.defaultdict(list)
for i,pid in sorted(paths.items()):
    assert pid in installed and pid not in ids,pid
    ids.add(pid)
    path=src/'Audio'/f'{i:04d}.wav'
    if not path.exists():continue
    with wave.open(str(path)) as f:
        rate=f.getframerate()
        n=f.getnframes()
        pcm=f.readframes(n)
        assert f.getsampwidth()==2 and f.getnchannels()==1 and 8000<=rate<=48000
        assert n>1000 and len(pcm)==n*2 and any(pcm)
    sha=hashlib.sha256(pcm).hexdigest()
    hashes[sha].append(pid)
    data.append(dict(i=i,id=pid,system=installed[pid],file=path.relative_to(src).as_posix(),hz=rate,sec=round(n/rate,3),sha=sha))
print(len(data),'recorded out of',len(installed),'installed;',len(hashes),'PCM hashes')
print('missing',sorted(set(installed)-{a['id'] for a in data})[:10])
print('duplicates',[v for v in hashes.values() if len(v)>1][:5])
if '--preview' not in sys.argv and (len(data)!=len(installed) or ids!=set(installed)):raise ValueError('incomplete')
for a in data:
    a['note']='Lautzeichen U+0327 übersprungen' if a['id'].startswith('victoria_') else ''
    if a['id']=='qwen_Sohee':a['note']='Mögliche Überschneidung mit MIO'
    if len(hashes[a['sha']])>1:a['note']+=' Gleiche Audiodaten wie '+', '.join(k for k in hashes[a['sha']] if k!=a['id'])
with (src/'Pruefliste.csv').open('w',encoding='utf-8-sig',newline='') as h:
    writer=csv.writer(h,delimiter=';')
    writer.writerow(['Nr.','Profil','System','WAV','Hz','Sekunden','SHA256 PCM','Hinweis'])
    for a in data:writer.writerow([a[k] for k in ('i','id','system','file','hz')]+[str(a['sec']).replace('.',','),a['sha'],a['note']])
html=(root/'Audition.html').read_text('utf8')
payload=json.dumps(data,ensure_ascii=False).replace('<',r'\u003c')
assert html.count('/*AUDIO_ROWS*/[]')==1
(src/'Stimmenvergleich.html').write_text(html.replace('/*AUDIO_ROWS*/[]',payload),'utf8')

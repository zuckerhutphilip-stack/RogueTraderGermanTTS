from pathlib import Path as P
import shutil,json,sys,struct
base=P(sys.argv[1]).resolve()
dest=P(sys.argv[2]).resolve()
out=dest/'Engines/tinytts'
out.mkdir(parents=True,exist_ok=False)
for f in (dest/'Engines/anna').glob('*.dll'):shutil.copy2(f,out)
shutil.copytree(base/'phon/espeakng_loader/espeak-ng-data',out/'espeak-ng-data')
for f in (base/'Rest/1492/xxl-without-malaysian/onnx').glob('*.int8.onnx'):shutil.copy2(f,out)
shutil.copy2(base/'Workers/TinyTTS.exe',out)
v=json.loads((base/'Kennungen/1492_meta.json').read_text('utf8'))
(out/'symbols.tsv').write_text(''.join(f'{k}\t{i}\n' for i,k in enumerate(v['symbols']) if len(k)==1),'utf8')
styles=json.loads((base/'Kennungen/1492_styles.json').read_text('utf8'))['styles']
with open(out/'styles.bin','wb') as f:
    for values in styles.values(): f.write(struct.pack('<59f',*(2.5*x for x in values)))
profiles=[]
for i,n in enumerate(v['speakers']):
    p=dict(model='tinytts.engine',speaker_id=i,id='tinytts_'+n,gender_hint='unknown')
    p['emotion_variants']={name:dict(model=p['model'],speaker_id=i,emotion_id=j) for j,name in enumerate(styles,1)}
    profiles.append(p)
(out/'profiles.json').write_text(json.dumps(dict(profiles=profiles)),'utf8')

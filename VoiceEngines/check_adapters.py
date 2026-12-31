"""Create an offline build inventory. This does not register untested profiles."""
from pathlib import Path
import sys,json,csv
base=Path(sys.argv[1]).resolve()
def read(path):
    return json.loads((base/path).read_bytes())
def metadata(i):
    m=read(f'Checks{i}.json')
    return m['sha'],{e['rfilename']:e for e in m['siblings']}
moss=metadata(1356)
human=metadata(309)
model=metadata(125)
rows=[]
for r in csv.DictReader((base/'OffeneProfile181.csv').open(encoding='utf-8-sig'),delimiter=';'):
    if r['System'] not in ('MOSS 4.55B','Humaneness 1.7'):continue
    key=r['Profil']
    if not key.replace('_','').isalnum():raise ValueError(key)
    if r['System']=='MOSS 4.55B':
        rev,index=moss
        path=f'voices/{key}/'
        p=read(f'Rest/1356/{path}profile.json')
        c=read(f'Rest/1356/{path}adapter_config.json')
        assert p['language']=='German' and p['cid']==key and c['r']==4
        assert c['base_model_name_or_path']=='laion/moss-tts-local-transformer-4.55b-voice-acting-v2'
        assert all('audio_lm_heads.'+str(i) in c['target_modules'] for i in range(12))
        file=path+'adapter_model.safetensors'
        rank,alpha=c['r'],c['lora_alpha']
        desc=p['name']
        root_rev=model[0]
    elif r['System']=='Humaneness 1.7':
        rev,index=human
        path=f'voice_loras/{key}/'
        c=read(f'Rest/309/{path}CONTRACT.json')
        rank,alpha=c['rank'],c['alpha']
        assert rank==32 and c['lora_targets']==146
        file=path+'adapter.safetensors'
        desc=key
        root_rev=rev
    else:continue
    assert r['Revision'].endswith(rev)
    e=index[file]
    rows.append(dict(System=r['System'],Profil=key,Name=desc,Basismodell_Revision=root_rev,
                     Adapter_Revision=rev,Datei=file,Bytes=e['size'],SHA256_Quelle=e['lfs']['sha256'],Rang=rank,Alpha=alpha))
assert len(rows)==155 and len({r['SHA256_Quelle'] for r in rows})==155
for name,weights in [('MOSS 4.55B',[model[1]['model.safetensors']]),('Humaneness 1.7',[v for k,v in human[1].items() if k.startswith('model-') and k.endswith('.safetensors')])]:
    group=[r for r in rows if r['System']==name]
    print(name,len(group),sum(r['Bytes'] for r in group),sum(w['size'] for w in weights))
with (base/'Adapter155.csv').open('x',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fieldnames=rows[0].keys(),delimiter=';')
    w.writeheader()
    w.writerows(rows)

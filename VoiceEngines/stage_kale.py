from pathlib import Path as P
import shutil,json,sys
base=P(sys.argv[1]).resolve()
dest=P(sys.argv[2]).resolve()
out=dest/'Engines/kale'
out.mkdir(parents=True,exist_ok=False)
for f in (dest/'Engines/tinyvoca').glob('*.dll'):shutil.copy2(f,out)
shutil.copytree(base/'phon/espeakng_loader/espeak-ng-data',out/'espeak-ng-data')
for f in ['Kale.exe','kale.pt']:shutil.copy2(base/'Workers'/f,out)
v=json.loads((base/'Kennungen/361_config.json').read_text('utf8'))['vocabulary']
(out/'symbols.tsv').write_text(''.join(f'{k}\t{val}\n' for k,val in v['vocab'].items()),'utf8')
profiles=[dict(model='kale.engine',speaker_id=i,id='kale_'+n,gender_hint='female' if '-f' in n else 'male') for i,n in enumerate(v['voices'])]
(out/'profiles.json').write_text(json.dumps(dict(profiles=profiles),indent=2),'utf8')

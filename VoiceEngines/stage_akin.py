from pathlib import Path as P
import shutil,json,sys
base=P(sys.argv[1]).resolve()
dest=P(sys.argv[2]).resolve()
out=dest/'Engines/akinvox'
out.mkdir(parents=True,exist_ok=False)
for f in (dest/'Engines/tinyvoca').glob('*.dll'):shutil.copy2(f,out)
shutil.copytree(base/'phon/espeakng_loader/espeak-ng-data',out/'espeak-ng-data')
for f in ['Akin.exe','akin.pt','akin.tsv']:shutil.copy2(base/'Workers'/f,out)
profiles=[dict(model='akinvox.engine',speaker_id=i,id='akinvox_'+n,gender_hint=g) for i,(n,g) in enumerate([('bernd','male'),('julia','female'),('mucky','unknown')])]
(out/'profiles.json').write_text(json.dumps(dict(profiles=profiles),indent=2),'utf8')

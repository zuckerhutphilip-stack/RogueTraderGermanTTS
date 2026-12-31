"""Stage the retained Reverb German presets from verified local assets."""
import hashlib,json,shutil,sys
from pathlib import Path
base=Path(sys.argv[1]).resolve()
if sys.argv[3]!='reverb':raise ValueError('System nicht in der Mod-Auswahl')
lib=base/'AudioCpp181'
src=base/'Rest 40'/'reverb-tts-q8_0.gguf'
meta=json.loads((base/'Checks40.json').read_bytes())
expected=next(e['lfs']['sha256'] for e in meta['siblings'] if e['rfilename']==src.name)
with src.open('rb') as f:
    if hashlib.file_digest(f,'sha256').hexdigest()!=expected:raise ValueError(src)
out=Path(sys.argv[2]).resolve()/'Engines'/'reverb'
out.mkdir(parents=True,exist_ok=True)
if any(out.iterdir()):raise FileExistsError(out)
for f in [base/'Workers'/'Reverb.exe',lib/'LICENSE',*(lib/'libs').glob('*.dll')]:
    shutil.copy2(f,out)
shutil.copy2(src,out/'model.gguf')
profiles=[dict(id='reverb_'+v,gender_hint=g,model='reverb.engine',speaker_id=i)
          for i,(v,g) in enumerate([('de_female_standard','female'),('de_male_standard','male')])]
(out/'profiles.json').write_text(json.dumps(dict(profiles=profiles),indent=2),'utf8')

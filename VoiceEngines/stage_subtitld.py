"""Stage the three local Subtitld packages for RogueTraderGermanTTS.

Usage: python stage_subtitld.py --output TTS --addon bluetts=PATH --model bluetts=PATH ...
Addon paths are extracted Windows package roots. Model paths contain the pinned revision folder.
"""
from pathlib import Path
import argparse,json,shutil

def main():
 p=argparse.ArgumentParser()
 p.add_argument('--output',required=True,type=Path)
 p.add_argument('--addon',action='append',default=[],required=True)
 p.add_argument('--model',action='append',default=[],required=True)
 a=p.parse_args()
 addons=dict(x.split('=',1) for x in a.addon)
 models=dict(x.split('=',1) for x in a.model)
 specs=json.loads((Path(__file__).parent/'SubtitldProfiles.json').read_text(encoding='utf-8-sig'))
 if set(addons)!=set(specs) or set(models)!=set(specs):raise ValueError('All three packages are required')
 for key,spec in specs.items():
  src=Path(addons[key]);data=Path(models[key]);dest=a.output/'Engines'/key
  if dest.exists():raise FileExistsError(dest)
  if not (src/'bin'/(key+'-addon.exe')).is_file():raise FileNotFoundError(src)
  default=spec['models'] if isinstance(spec['models'],dict) else next(m for m in spec['models'] if m.get('default'))
  revision=default['revision']
  if not (data/revision).is_dir():raise FileNotFoundError(data/revision)
  dest.mkdir(parents=True)
  ignore=shutil.ignore_patterns('*.pdb','*.xnnpack-cache','__pycache__')
  shutil.copytree(src/'bin',dest,dirs_exist_ok=True,ignore=ignore)
  shutil.copytree(data/revision,dest/'Models'/key/revision,ignore=ignore)
  lic=dest/'Licenses';lic.mkdir()
  for name in ('LICENSE','README.md','manifest.json'):
   shutil.copy2(src/name,lic/name)
  if (src/'THIRD_PARTY_LICENSES').is_dir():
   shutil.copytree(src/'THIRD_PARTY_LICENSES',lic/'THIRD_PARTY_LICENSES')
  voices=spec['voices']
  (dest/'voices.json').write_text(json.dumps({'voices':[v['voice'] for v in voices]},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
  profiles=[dict(id=v['id'],model=spec['model'],speaker_id=i,gender_hint=v['gender']) for i,v in enumerate(voices)]
  (dest/'profiles.json').write_text(json.dumps({'profiles':profiles},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
  print(key,len(profiles),'profiles staged',flush=True)
if __name__=='__main__':main()


"""Assemble local optional packs from previously verified assets. No network access."""
from pathlib import Path as P
import shutil,json,sys,ast
base=P(sys.argv[1]).resolve()
dest=P(sys.argv[2]).resolve()
dest.mkdir(parents=True,exist_ok=False)
def copy(src,folder):
    src=base/src
    folder.mkdir(parents=True,exist_ok=True)
    if src.is_dir():shutil.copytree(src,folder/src.name)
    else:shutil.copy2(src,folder)
def profile(name,sid,label,gender='unknown'):
    return dict(id=name+'_'+label,gender_hint=gender,model=name+'.engine',speaker_id=sid)
def save(folder,profiles):
    (folder/'profiles.json').write_text(json.dumps(dict(profiles=profiles),indent=2),'utf8')
for name in ['tinyvoca','victoria']:
    folder=dest/'Engines'/name
    folder.mkdir(parents=True)
    if name=='tinyvoca':
        copy('Workers/TinyVoca.exe',folder)
        copy('tiny6.pt',folder)
        for lib in ['c10','torch','torch_cpu','libiomp5md','fbgemm','asmjit','libiompstubs5md']:
            copy('torchcpu/torch/lib/'+lib+'.dll',folder)
        for f in ['espeak-ng.dll','espeak-ng-data']:copy('phon/espeakng_loader/'+f,folder)
        data=ast.parse((base/'Tiny6/src/tiny_voca/text.py').read_text('utf8'))
        vocab={s.targets[0].id:ast.literal_eval(s.value) for s in data.body if isinstance(s,ast.Assign) and isinstance(s.targets[0],ast.Name) and s.targets[0].id in ['PUNCTUATION','CONSONANTS','VOWELS']}
        symbols=('<pad>','<bos>','<eos>','<sp>','<unk>')+vocab['PUNCTUATION']+vocab['CONSONANTS']+vocab['VOWELS']
        (folder/'symbols.txt').write_bytes(('\n'.join(symbols)+'\n').encode())
        cfg=json.loads((base/'Tiny6/config.json').read_text('utf8'))
        profiles=[]
        for i,k in enumerate(cfg['speakers']):
            if k=='f04':continue
            p=profile(name,i,k,{'f':'female','m':'male'}.get(k[0],'unknown'))
            p['emotion_variants']={e:dict(model=p['model'],speaker_id=i,emotion_id=j) for j,e in enumerate(cfg['emotions'])}
            profiles.append(p)
        save(folder,profiles)
    else:
        shutil.copy2(base/'Workers'/('Victoria.exe' if name=='victoria' else 'Sherpa.exe'),folder/'Sherpa.exe')
        for f in ['onnxruntime.dll','sherpa-onnx-c-api.dll']:copy(('legacy' if name=='victoria' else 'libs')+'/sherpa_onnx/lib/'+f,folder)
        for src in (base/'Victoria').iterdir():copy(src,folder)
        copy('vits-piper-de_DE-thorsten-medium/espeak-ng-data',folder)
        save(folder,[profile(name,0,'de','female')])

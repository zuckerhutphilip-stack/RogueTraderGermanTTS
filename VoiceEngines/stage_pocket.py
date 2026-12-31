from pathlib import Path as P
import shutil,json,sys,struct
base=P(sys.argv[1]).resolve()
dest=P(sys.argv[2]).resolve()
sys.path[:0]=[str(base/'libs'),str(base/'pocketlibs')]
from sentencepiece import sentencepiece_model_pb2 as pb
from safetensors.numpy import load_file
import numpy as np
converted=len(sys.argv)>3 and sys.argv[3]=='kokoro'
keyname='pocketkokoro' if converted else 'pocket'
root=base/('Rest/1421/onnx/german' if converted else 'Rest/492')
voices=base/'Rest/1444/german' if converted else root/'voices'
out=dest/'Engines'/keyname
out.mkdir(parents=True,exist_ok=False)
ort=P.home()/'.nuget/packages/microsoft.ml.onnxruntime/1.32.0/runtimes/win-x64/native'
for f in [base/'Workers/PocketVoice.exe',ort/'onnxruntime.dll',ort/'onnxruntime_providers_shared.dll',*root.glob('*.onnx')]:
    # The worker uses one set of filenames. The newer flow and decoder remain FP32.
    filename={'flow_lm_flow.onnx':'flow_lm_flow_int8.onnx','mimi_decoder.onnx':'mimi_decoder_int8.onnx'}.get(f.name,f.name)
    shutil.copy2(f,out/filename)
m=pb.ModelProto.FromString((root/'tokenizer.model').read_bytes())
assert m.trainer_spec.model_type==1 and m.normalizer_spec.name=='identity' and m.trainer_spec.byte_fallback
with open(out/'vocab.tsv','w',encoding='utf8') as f:
    for i,x in enumerate(m.pieces):
        if x.type==1:f.write(f'{i} {x.score} {x.piece}\n')
cfg=json.loads((root/'bundle.json').read_text('utf8'))
with open(out/'states.txt','w') as f:
    for k in ['flow_lm','mimi']:
        for x in cfg[k+'_state_manifest']:print(x['dtype'],x['fill'],len(x['shape']),*x['shape'],file=f)
profiles=[]
for i,p in enumerate(sorted(voices.glob('*.safetensors'))):
    v=load_file(p)
    with open(out/f'voice{i}.bin','wb') as f:
        for j in range(6):
            key=f'transformer.layers.{j}.self_attn/'
            n=int(v[key+'offset'].item())
            assert v[key+'cache'].shape==(2,1,n,16,64)
            f.write(struct.pack('<i',n))
            v[key+'cache'].astype('<f4').tofile(f)
    profiles.append(dict(id=keyname+'_'+p.stem,model=keyname+'.engine',speaker_id=i,gender_hint='unknown'))
assert len(profiles)==(37 if converted else 26)
(out/'profiles.json').write_text(json.dumps(dict(profiles=profiles),indent=2),'utf8')

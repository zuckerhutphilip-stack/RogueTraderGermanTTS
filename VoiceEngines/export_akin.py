"""Local build of the German fixed-voice adapter. Never downloads weights at runtime."""
import sys,json,pathlib,hashlib
base=pathlib.Path(sys.argv[1]).resolve()
sys.path[:0]=[str(base/x) for x in ('torchcpu','KaleTools','libs','.')]
import torch
# Keep sequence lengths dynamic when tracing the upstream packed LSTMs.
source=base/'Akin/native_models.py'
reference=source.with_suffix('.py.original')
if not reference.exists():
    import shutil
    shutil.copy2(source,reference)
source.write_text(reference.read_text('utf8').replace('_lengths.cpu().numpy()','_lengths.cpu()'),'utf8')
from Akin import native_runtime as rt
from Akin.language_weights import _validated_targets
from Akin.kokoro_symbols import dicts
torch.set_num_threads(3)
p=base/'Rest/633/adapters/de'
def load(f):return torch.load(f,weights_only=True,map_location='cpu')
cfg=json.loads((p/'config.json').read_text('utf8'))
weights=base/'Akin/kokoro-v1_0.pth'
assert hashlib.sha256(weights.read_bytes()).hexdigest()==cfg['base_sha256']
stock=load(weights)
adapter=load(p/'adapter.pt')
core=rt.make_core(cfg['architecture'],cfg['plbert_config'])
for k,module in core.items():
    state={s.removeprefix('module.'):v for s,v in stock[k].items()}
    module.load_state_dict(state,strict=True)
    module.eval()
rt.fold(core)
for target in adapter['targets']:
    sub=core[target['root']].get_submodule(target['module'])
    key=target['parameter']
    if key in sub._buffers:
        weight=getattr(sub,key)
        delattr(sub,key)
        sub.register_parameter(key,torch.nn.Parameter(weight,requires_grad=False))
with torch.no_grad():
    for m,key,a,b,w,alpha,_ in _validated_targets(core,adapter,cfg['base_sha256']):
        w.add_((b@a).reshape(w.shape)*(alpha/a.shape[0]))
voices=torch.cat([load(p/f'voices/AV_{name}.pt')[0].reshape(1,256) for name in ['bernd','julia','mucky']])
class Akin(torch.nn.Module):
    def __init__(self):
        super().__init__()
        self.net=torch.nn.ModuleDict(core)
        self.register_buffer('voices',voices)
    def forward(self,x,speaker):
        mask=torch.zeros_like(x,dtype=torch.bool)
        length=torch.ones_like(x).sum(1)
        v=self.voices.index_select(0,speaker)
        hidden=self.net.bert(x,attention_mask=(~mask).int())
        h=self.net.predictor.text_encoder(self.net.bert_encoder(hidden).transpose(-1,-2),v[:,128:],length,mask)
        y,_=self.net.predictor.lstm(h)
        n=self.net.predictor.duration_proj(y).sigmoid().sum(-1)[0].round().clamp_min(1).long()
        ix=torch.repeat_interleave(torch.arange(x.shape[1]),n)[:3600]
        pitch,noise=self.net.predictor.F0Ntrain(h.transpose(-1,-2).index_select(2,ix),v[:,128:])
        content=self.net.text_encoder(x,length,mask).index_select(2,ix)
        return rt.safe_wave(self.net.decoder(content,pitch,noise,v[:,:128])).flatten()
m=Akin().eval()
with torch.no_grad():
    x=torch.tensor([[0,46,47,158,70,16,64,156,102,56,62,4,0]])
    t=torch.jit.trace(m,(x,torch.tensor([0])),check_trace=False)
    for i in range(3):
        args=(x.repeat(1,i+1),torch.tensor([i]))
        a=t(*args)
        b=m(*args)
        print(i,a.shape,b.shape,torch.isfinite(a).all(),a.std(),b.std())
        assert torch.isfinite(a).all() and a.numel()==b.numel()
    torch.jit.save(t,str(base/'Workers/akin.pt'))
(base/'Workers/akin.tsv').write_text(''.join(f'{k}\t{v}\n' for k,v in dicts.items() if k),'utf8')

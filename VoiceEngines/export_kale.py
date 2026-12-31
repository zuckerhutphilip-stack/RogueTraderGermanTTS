"""Build-time export from the pinned Fraunhofer Kale generator sources."""
import sys,json,pathlib
base=pathlib.Path(sys.argv[1]).resolve()
sys.path[:0]=[str(base/x) for x in ('torchcpu','KaleTools','libs','.')]
import torch
from safetensors.torch import load_file
from KaleVendor.kale.model import R2Ac,R2Text
torch.set_num_threads(2)
v=json.loads((base/'Kennungen/361_config.json').read_text('utf8'))['vocabulary']
class Kale(torch.nn.Module):
    def __init__(self):
        super().__init__()
        self.text=R2Text()
        self.audio=R2Ac()
        self.register_buffer('required',torch.tensor(v['required_ids']),persistent=False)
        self.register_buffer('stress',torch.tensor(v['stress_ids']),persistent=False)
    def forward(self,x,speaker):
        mask=torch.zeros_like(x,dtype=torch.bool)
        length=torch.ones_like(x).sum(1)
        h,d,s=self.text.dur_feats(x,length,mask,speaker)
        n=d.sigmoid().sum(-1).round().long()[0]
        n=torch.maximum(n,torch.isin(x[0],self.required).long())
        n=torch.where(torch.isin(x[0],self.stress),0,n)
        ix=torch.repeat_interleave(torch.arange(x.shape[1]),n)[:1800]
        f0,energy=self.text.predictor.F0Ntrain(h.transpose(-1,-2).index_select(2,ix),s)
        f0=torch.where(f0>=25.,f0,torch.zeros_like(f0))
        encoded=self.audio.te(x,length,mask).index_select(2,ix)
        noise=torch.randn(1,ix.shape[0]*600)
        return self.audio(encoded,f0,energy,noise=noise,vid=speaker)[0].flatten()
m=Kale()
m.load_state_dict(load_file(str(base/'Kennungen/361_model.safetensors')))
m.eval()
with torch.no_grad():
    ids=torch.tensor([[0,46,29,70,16,64,156,102,56,62,4,0]])
    t=torch.jit.trace(m,(ids,torch.tensor([0])),check_trace=False)
    for i in range(4):
        args=(ids.repeat(1,i+1),torch.tensor([i]))
        a=t(*args)
        assert torch.isfinite(a).all() and a.numel()==m(*args).numel()
        print(i,a.shape)
    torch.jit.save(t,str(base/'Workers/kale.pt'))

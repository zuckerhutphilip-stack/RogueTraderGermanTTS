"""Build-time export from the pinned Fraunhofer Kale generator sources."""
import sys,json,pathlib
if pathlib.Path(sys.argv[2]).exists(): raise FileExistsError(sys.argv[2])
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
    def forward(self,x,speaker,noise_input):
        mask=torch.zeros_like(x,dtype=torch.bool)
        length=torch.ones_like(x).sum(1)
        h,d,s=self.text.dur_feats(x,length,mask,speaker)
        n=d.sigmoid().sum(-1).round().long()[0]
        n=torch.maximum(n,(x[0][:,None]==self.required[None,:]).any(1).long())
        n=torch.where((x[0][:,None]==self.stress[None,:]).any(1),0,n)
        ix=torch.repeat_interleave(torch.arange(x.shape[1]),n)[:1800]
        f0,energy=self.text.predictor.F0Ntrain(h.transpose(-1,-2).index_select(2,ix),s)
        f0=torch.where(f0>=25.,f0,torch.zeros_like(f0))
        encoded=self.audio.te(x,length,mask).index_select(2,ix)
        noise=noise_input[:,:ix.shape[0]*600]
        return self.audio(encoded,f0,energy,noise=noise,vid=speaker)[0].flatten()

from KaleVendor.kale.onnx import HeadX,strip
class CompatibleHead(HeadX):
    def forward(self,x,f0,noise=None,c0=None):
        return super().forward(x,f0,noise)
m=Kale()
m.load_state_dict(load_file(str(base/'Kennungen/361_model.safetensors')))
m.eval()
x=torch.tensor([[0,46,29,70,16,64,156,102,56,62,4,0]])
noise=torch.randn(1,1800*600)
with torch.no_grad():
 ref=m(x,torch.tensor([0]),noise)
 m.audio.dec.head=CompatibleHead(m.audio.dec.head)
 strip(m)
 y=m(x,torch.tensor([0]),noise)
 print('head parity',ref.shape,y.shape,'rms',((ref-y).square().mean().sqrt().item()),flush=True)
 assert ref.shape==y.shape and torch.isfinite(y).all()
 torch.onnx.export(m,(x,torch.tensor([0]),noise),sys.argv[2],opset_version=17,dynamo=False,
 input_names=['ids','speaker','noise'],output_names=['audio'],
 dynamic_axes={'ids':{1:'tokens'},'noise':{1:'noise_samples'},'audio':{0:'samples'}})
 print('export OK',flush=True)
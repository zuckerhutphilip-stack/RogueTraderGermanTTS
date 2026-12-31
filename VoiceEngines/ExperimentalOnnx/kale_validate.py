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

import numpy as np, onnx, onnxruntime as ort, copy, time
m=Kale()
m.load_state_dict(load_file(str(base/'Kennungen/361_model.safetensors')))
m.eval()
adapt=Kale()
adapt.load_state_dict(load_file(str(base/"Kennungen/361_model.safetensors")))
adapt.eval()
adapt.audio.dec.head=CompatibleHead(adapt.audio.dec.head)
strip(adapt)
onnx.checker.check_model(sys.argv[2])
opts=ort.SessionOptions()
opts.intra_op_num_threads=2
sess=ort.InferenceSession(sys.argv[2],sess_options=opts,providers=['CPUExecutionProvider'])
print('inputs',[(x.name,x.shape) for x in sess.get_inputs()],flush=True)
cases=[[0,46,29,70,16,64,156,102,56,62,4,0],
 [0,43,16,46,47,51,4,0],
 [0,46,29,70,16,64,156,102,56,62,4,16,43,44,48,50,53,4,0]]
with torch.no_grad():
 for i,ids in enumerate(cases):
  for sp in range(4):
   x=torch.tensor([ids]); speaker=torch.tensor([sp]); noise=torch.randn(1,1800*600)
   a=m(x,speaker,noise); b=adapt(x,speaker,noise)
   start=time.perf_counter()
   try:
    y=sess.run(None,{'ids':x.numpy(),'speaker':speaker.numpy(),'noise':noise.numpy()})[0]
    rms=float(np.sqrt(np.mean((a.numpy()-y)**2))) if tuple(a.shape)==y.shape else None
    assert rms is not None and rms < 0.0001, (i,sp,rms)
    print(i,sp,'shapes',tuple(a.shape),y.shape,'head',float((a-b).square().mean().sqrt()) if a.shape==b.shape else None,'rms',rms,'time',round(time.perf_counter()-start,3),flush=True)
   except Exception: raise
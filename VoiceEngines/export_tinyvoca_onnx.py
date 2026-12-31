import sys,json,math,pathlib
base=pathlib.Path(sys.argv[1])
sys.path.insert(0,str(base))
import torch
from torch import nn
from trace_version import KartoffelTinyVocaV6,Config,EMOTIONS
torch.set_num_threads(2)
raw=json.loads((base/"config.json").read_text(encoding="utf8"))
voc=raw.pop("vocoder",{});arch=raw.pop("arch",{});emos=tuple(raw.pop("emotions",EMOTIONS));extra=raw.pop("extra_speakers",1);raw.pop("model_format",None)
model=KartoffelTinyVocaV6(Config.from_dict(raw),arch,voc,emos,extra).eval()
jit=torch.jit.load(sys.argv[2],map_location="cpu").eval()
sd=jit.state_dict(); model.load_state_dict({k:v for k,v in sd.items() if k in model.state_dict()},strict=True); print("extra",set(sd)-set(model.state_dict()),flush=True)
import torch.nn.functional as F
class RealVocoder(nn.Module):
 def __init__(self,v):
  super().__init__();self.v=v
  n=v.n_fft;hop=v.hop_istft;self.n=n;self.hop=hop
  k=torch.arange(n//2+1,dtype=torch.float64)[:,None]
  t=torch.arange(n,dtype=torch.float64)[None,:]
  ang=2*math.pi*k*t/n
  win=v.win.double()[None,:]
  c=torch.cos(ang)*win;sn=-torch.sin(ang)*win
  self.register_buffer("analysis",torch.cat((c,sn),dim=0).float().unsqueeze(1))
  factors=torch.full((n//2+1,1),2./n,dtype=torch.float64)
  factors[0]=1./n;factors[-1]=1./n
  self.register_buffer("synthesis",torch.cat((c*factors,sn*factors),dim=0).float().unsqueeze(1))
  self.register_buffer("window2",v.win.float().square().view(1,1,n))
 def forward(self,mel,f0,uv):
  v=self.v;n=self.n;hop=self.hop;bins=v.n_bins
  x=((mel.float()+5.)/5.).transpose(1,2)
  har=v.sine(f0,uv,mel)
  spec=F.conv1d(F.pad(har.unsqueeze(1),(n//2,n//2),mode="reflect"),self.analysis,stride=hop)
  har_feat=spec[:,:,:-1]
  x=v.conv_pre(x)
  for up,nc,rbs in zip(v.ups,v.noise_convs,v.resblocks):
   x=up(F.leaky_relu(x,0.1))+nc(har_feat)
   x=sum(rb(x) for rb in rbs)/len(rbs)
  x=v.conv_post(v.act_post(x)).float()
  lm=x[:,:bins,:].clamp(-10.,6.)
  re=x[:,bins:2*bins,:];im=x[:,2*bins:,:]
  norm=torch.sqrt(re*re+im*im+1e-8);mag=torch.exp(lm)
  both=torch.cat((mag*(re/norm),mag*(im/norm)),dim=1)
  both=F.pad(both,(0,1),mode="replicate")
  wav=F.conv_transpose1d(both,self.synthesis,stride=hop)
  den=F.conv_transpose1d(torch.ones_like(both[:,:1,:]),self.window2,stride=hop)
  wav=wav/den.clamp_min(1e-8)
  return wav[:,0,n//2:-n//2]
class Export(nn.Module):
 def __init__(self,m):
  super().__init__();self.m=m;self.vocoder=RealVocoder(m.vocoder)
 def forward(self,tokens,stress,sp,emo):
  m=self.m;device=tokens.device
  style=m._get_style(sp,emo)
  tm=torch.ones_like(tokens,dtype=torch.bool)
  h=(m.tokens(tokens)+m.stress(stress))*tm.unsqueeze(-1).float()
  for blk in m.encoder:h=blk(h,tm,style)
  dx=h.transpose(1,2)
  for blk in m.dur_blocks:dx=blk(dx,style)
  dout=m.dur_head(dx.transpose(1,2)).float()
  raw=(torch.exp(dout[...,0].clamp(0.,5.5))-1.)
  present=m.phone_tokens[tokens] | (torch.sigmoid(dout[...,1])>0.5)
  dur=torch.where(present,raw.round().clamp_min(1.),torch.zeros_like(raw)).long()[0]
  ends=torch.cumsum(dur,0)
  n=dur.sum().clamp_min(1)
  pos=torch.arange(n,device=device)
  idx=(pos[:,None]>=ends[None,:]).long().sum(1).clamp_max(dur.shape[0]-1)
  fr=h[0,idx].unsqueeze(0)
  d=dur[idx].float().clamp_min(1.)
  rel=(pos.float()-(ends-dur)[idx].float())/d
  feats=torch.stack((rel,1.-rel,torch.sin(math.pi*rel),torch.log1p(d)/4.),dim=-1).unsqueeze(0)
  fr=fr+m.pos_proj(feats)
  fm=torch.ones_like(pos,dtype=torch.bool).unsqueeze(0)
  ph=fr
  for blk in m.prosody_blocks:ph=blk(ph,fm,style)
  prosody=m.prosody_head(ph)
  uv=torch.sigmoid(prosody[...,1])
  cond=torch.stack((prosody[...,0].clamp(-2.,1.5),uv,prosody[...,2].clamp(-4.5,3.)),dim=-1)
  ac=ph+m.prosody_proj(cond)
  for blk in m.decoder:ac=blk(ac,fm,style)
  x=m.mel_head(ac)
  x=x+ m.default_noise_scale*torch.randn_like(x)
  for step in range(m.default_flow_steps):
   dt=1./m.default_flow_steps
   t=torch.full((x.shape[0],),step*dt,device=device)
   x=x+dt*m.flow.velocity(x,t,ac,style)
  mel=x*5.-5.
  f0=(m.cfg.pitch_reference_hz*torch.exp(prosody[...,0])).clamp(m.cfg.f0_min,m.cfg.f0_max)
  wav=self.vocoder(mel,f0,uv)[0]
  return wav*(0.92/wav.abs().max().clamp_min(0.000001))
wrapper=Export(model).eval()
tokens=torch.tensor([[0,15,25,16,30,4,0]]);stress=torch.zeros_like(tokens);sp=torch.tensor([0]);emo=torch.tensor([0])
with torch.no_grad():
 print("steps",model.default_flow_steps,"noise",model.default_noise_scale,"shape",wrapper(tokens,stress,sp,emo).shape,flush=True)
 torch.onnx.export(wrapper,(tokens,stress,sp,emo),sys.argv[3],opset_version=17,dynamo=False,
  input_names=["tokens","stress","speaker","emotion"],output_names=["audio"],
  dynamic_axes={"tokens":{1:"length"},"stress":{1:"length"},"audio":{0:"samples"}},do_constant_folding=False)
import onnx
onnx.checker.check_model(sys.argv[3])
print("export OK",flush=True)

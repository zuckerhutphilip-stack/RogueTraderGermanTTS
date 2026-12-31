"""Export one EveryVoice CSS10 checkpoint pair to a CPU TorchScript worker."""
from pathlib import Path
import sys,json,hashlib,shutil
root=Path(sys.argv[1]).resolve()
sys.path[:0]=[str(root/d) for d in ('torchcpu','libs')]
import torch
import torch.nn.functional as F
torch.set_num_threads(3)
out=root/'Sprachpakete1/Engines/css'
out.mkdir(exist_ok=True)
def load(name):
    p=root/'Rest/1490'/name
    m=json.loads((root/'Checks1490.json').read_bytes())
    sha=next(x['lfs']['sha256'] for x in m['siblings'] if x['rfilename']==name)
    with p.open('rb') as f:assert hashlib.file_digest(f,'sha256').hexdigest()==sha
    return torch.load(p,map_location='cpu',weights_only=True,mmap=True)
c=load('feature_prediction.ckpt')
w=c['state_dict']
v=load('vocoder.ckpt')['state_dict']
symbols=c['hyper_parameters']['config']['text']['symbols']
tags='<EXCL> <EPS> <QINT> <QUOTE> <PERIOD> <COMMA> <COLON> <SEMICOL> <HYPHEN> <PAREN>'.split()
all_symbols=set(tags)
for k,vs in symbols.items():
    if k=='punctuation':
        for group in vs.values():all_symbols.update(group)
    else:all_symbols.update(vs)
vocab=['\x80',' ']+sorted(all_symbols,key=lambda t:(-len(t),t))
print(len(vocab),len(w['text_input_layer.weight']))
assert len(vocab)==len(w['text_input_layer.weight'])
def linear(x,k):return F.linear(x,w[k+'.weight'],w[k+'.bias'])
def norm(x,k):return F.layer_norm(x,(256,),w[k+'.weight'],w[k+'.bias'])
def bn(x,k):return F.batch_norm(x,*[w[k+'.'+n] for n in ('running_mean','running_var','weight','bias')])
def conv(x,k,pad=0,g=1):return F.conv1d(x,w[k+'.weight'],w[k+'.bias'],padding=pad,groups=g)
def feed(x,k):
    return x+0.5*linear(F.silu(linear(norm(x,k+'.0'),k+'.1')),k+'.4')
def conformer(x,stack):
    pos=torch.arange(x.size(1),dtype=x.dtype)[:,None]*w['position_embedding.inv_freq']
    x=x+torch.cat([pos.sin(),pos.cos()],-1)
    for i in range(4):
        k=stack+'.conformer_layers.'+str(i)+'.'
        x=feed(x,k+'ffn1.sequential')
        a=k+'self_attn.'
        qkv=F.linear(norm(x,k+'self_attn_layer_norm'),w[a+'in_proj_weight'],w[a+'in_proj_bias'])
        q,key,val=qkv.reshape(1,-1,3,2,128).permute(2,0,3,1,4).unbind(0)
        x=x+linear(F.scaled_dot_product_attention(q,key,val).transpose(1,2).reshape(1,-1,256),a+'out_proj')
        y=norm(x,k+'conv_module.layer_norm').transpose(1,2)
        b=k+'conv_module.sequential.'
        y=conv(F.glu(conv(y,b+'0'),1),b+'2',4,256)
        x=x+conv(F.silu(bn(y,b+'3')),b+'5').transpose(1,2)
        x=norm(feed(x,k+'ffn2.sequential'),k+'final_layer_norm')
    return x
def predict(x,kind):
    p='variance_adaptor.'+kind+'_predictor.'
    for i in range(5):
        k=p+f'conv.{i}.layers.'
        a=k+'0.module.model.'
        y=conv(x.transpose(1,2),a+'0',1,256)
        x=norm(conv(y,a+'1').transpose(1,2).relu(),k+'2')
    return linear(x,p+'linear').squeeze(-1)
vweights={}
for k in v:
    if k.startswith('generator.') and k.endswith('.bias'):
        prefix=k[:-5]
        if prefix+'.parametrizations.weight.original0' in v:
            a=v[prefix+'.parametrizations.weight.original0']
            b=v[prefix+'.parametrizations.weight.original1']
            vweights[prefix]=torch._weight_norm(b,a,0)
def gen(x,name,pad,dilation=1,stride=1):
    k='generator.'+name
    fn=F.conv_transpose1d if stride>1 else F.conv1d
    return fn(x,vweights[k],v[k+'.bias'],stride=stride,padding=pad,dilation=dilation)
def act(x):return F.leaky_relu(x,0.1)
def synth(ids):
    x=conformer(w['text_input_layer.weight'][ids],'encoder')+w['speaker_embedding.weight'][0]
    for kind in ['energy','pitch']:
        a='variance_adaptor.'+kind
        x=x+w[a+'_embedding.weight'][torch.bucketize(predict(x,kind),w[a+'_bins'])]
    dur=(predict(x,'duration').exp()-1).round().clamp(0,100).long()
    x=torch.repeat_interleave(x,dur[0],dim=1)[:,:1200]
    mel=linear(conformer(x,'decoder'),'mel_linear').transpose(1,2)
    y=mel
    for i in range(5):
        a=f'postnet.convolutions.{i}.'
        y=bn(conv(y,a+'0.conv',2),a+'1')
        if i!=4:y=y.tanh()
    x=gen(mel+y,'conv_pre',3)
    for i,s in enumerate([8,8,2,2]):
        x=gen(act(x),f'ups.{i}',s//2,stride=s)
        paths=[]
        for j,k in enumerate([3,7,11]):
            y=x
            for n,d in enumerate([1,3,5]):
                a=f'resblocks.{i*3+j}.convs'
                z=gen(act(y),a+f'1.{n}',k//2*d,d)
                y=y+gen(act(z),a+f'2.{n}',k//2)
            paths.append(y)
        x=sum(paths)/3
    return gen(F.leaky_relu(x),'conv_post',3).tanh().flatten()
def encode(text):return torch.tensor([[vocab.index(t) for t in text]])
with torch.no_grad():
    traced=torch.jit.trace(synth,encode('Guten Morgen!'),check_trace=False)
    for text in ['War das eine Frage?', 'Bist du noch da? Und wie geht es dir heute?']:
        a=encode(text)
        ref=synth(a)
        result=traced(a)
        print(text,len(result),float(result.std()))
        assert torch.allclose(result,ref,atol=1e-5) and 11025<len(result)<220500 and result.std()>0.002
    traced.save(str(out/'css.pt'))
(out/'symbols.tsv').write_text(''.join(f'{t}\t{i}\n' for i,t in enumerate(vocab) if i and len(t)==1),encoding='utf8')
for f in (out.parent/'kale').glob('*.dll'):
    if not f.name.startswith('espeak'):shutil.copy2(f,out)
shutil.copy2(root/'Workers/CssVoice.exe',out)
(out/'profiles.json').write_text(json.dumps(dict(profiles=[dict(id='css_de_css10',model='css.engine',speaker_id=0,gender_hint='unknown')])),encoding='utf8')

import ctypes as c,struct,subprocess,sys,pathlib,numpy as np,os
root=pathlib.Path(sys.argv[1]).resolve()
dll=pathlib.Path(sys.argv[2]).resolve()
with os.add_dll_directory(str(root)):
 lib=c.CDLL(str(dll))
lib.rt_open.argtypes=[c.c_char_p]
lib.rt_open.restype=c.c_void_p
lib.rt_close.argtypes=[c.c_void_p]
lib.rt_close.restype=None
ptr=c.POINTER(c.c_float)
lib.rt_speak.argtypes=[c.c_void_p,c.c_int,c.c_char_p,c.POINTER(ptr),c.POINTER(c.c_int)]
cases=[(i,t.encode()) for i in [0,1] for t in ['Der Warp ist still.', 'Als der Freihändler die Brücke betrat, meldete der Aufseher einen Ausfall der Generatoren.']]
ref=[]
with subprocess.Popen([str(root/'Reverb.exe'),'reverb'],cwd=root,stdin=subprocess.PIPE,stdout=subprocess.PIPE) as p:
 for i,t in cases:
  p.stdin.write(struct.pack('<iifi',i,0,1.,len(t))+t)
  p.stdin.flush()
  hz,n=struct.unpack('<ii',p.stdout.read(8))
  ref.append((hz,np.frombuffer(p.stdout.read(n*4),'<f4')))
 p.stdin.close()
 p.wait(timeout=15)
ctx=lib.rt_open(str(root/'model.gguf').encode())
if not ctx: raise RuntimeError('rt_open')
try:
 for (i,t),(hz,x) in zip(cases,ref):
  pcm=ptr()
  rate=c.c_int()
  n=lib.rt_speak(ctx,i,t,c.byref(pcm),c.byref(rate))
  if n<=0 or n>rate.value*90 or rate.value!=hz:raise RuntimeError((n,rate.value))
  y=np.ctypeslib.as_array(pcm,(n,))
  print(i,hz,len(x),n,'equal',np.array_equal(x,y),'finite',np.isfinite(y).all(),flush=True)
  if not np.isfinite(y).all() or not np.any(y):raise RuntimeError('invalid audio')
finally: lib.rt_close(ctx)

from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/ToyPiano'
rng=np.random.default_rng(197204)
N=256
albedo=np.zeros((N*2,N*4,3),float);normal=np.zeros_like(albedo)
for cell,color in enumerate([(77,113,124),(49,52,47),(90,125,133),(183,169,135),(65,54,46),(110,81,52),(145,115,68),(69,49,31)]):
 broad=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 noise=rng.normal(0,1,(N,N));y,x=np.indices((N,N));edge=(np.maximum(abs(x-N/2),abs(y-N/2))/(N/2))**8
 h=.23*noise+.45*broad
 light=18*broad+2.2*noise-5*edge
 if cell in [0,2]:
  # Faded painted grain, a handful of uneven exposed small scuffs, and
  # nonperiodic streaks. No baked light or fake panel geometry.
  coarse=np.asarray(Image.fromarray(rng.integers(10,240,(N,9),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
  light+=7*coarse;h+=.28*coarse
  wear=Image.new('L',(N,N));d=ImageDraw.Draw(wear)
  for _ in range(23):
   xx=int(rng.integers(0,N));yy=int(rng.integers(0,N));length=int(rng.integers(3,19))
   d.line([(xx,yy),(xx+length,yy+int(rng.integers(-2,3)))],fill=int(rng.integers(30,110)),width=1)
  sc=np.array(wear).astype(float)/255
  tint=np.stack((sc*37,sc*11,-sc*20),axis=2);h-=sc*.7
 else:tint=0
 if cell==3:light=12*broad+1.6*noise-5*edge
 if cell==4:light=10*broad+1.8*noise
 dy,dx=np.gradient(h);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//4)*N;col=cell%4*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]+tint
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(root/'PianoShell.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(root/'PianoNormal.png')

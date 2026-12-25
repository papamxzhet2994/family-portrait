from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/CassetteRecorder'
rng=np.random.default_rng(198206)
N=256
albedo=np.zeros((N*2,N*4,3),float);normal=np.zeros_like(albedo)
for cell,color in enumerate([(83,66,59),(31,32,31),(153,142,116),(66,88,84),(132,50,40),(66,67,62),(106,99,81),(50,48,44)]):
 broad=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 noise=rng.normal(0,1,(N,N));fleck=(rng.random((N,N))<.008)
 h=.20*noise+.38*broad+.45*fleck
 light=18*broad+2.5*noise+6*fleck
 if cell==3: light=8*broad+.6*noise;h=.02*noise
 if cell==0:light+=3*np.sin(np.indices((N,N))[1]*.03)
 dy,dx=np.gradient(h);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//4)*N;col=cell%4*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(root/'CassetteCloth.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(root/'CassetteNormal.png')

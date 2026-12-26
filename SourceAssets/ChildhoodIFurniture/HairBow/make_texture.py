from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/HairBow'
rng=np.random.default_rng(197603)
N=256
albedo=np.zeros((N*2,N*4,3),float);normal=np.zeros_like(albedo)
# Muted sage woven ribbon, burgundy cloth knot, narrow lighter matching hem,
# dark red seam and spare swatches. No synthetic sheen or baked lighting.
for cell,color in enumerate([(112,133,122),(121,64,55),(128,145,131),(132,77,64),(88,95,84),(124,91,64),(93,70,58),(112,104,89)]):
 broad=np.asarray(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 noise=rng.normal(0,1,(N,N));y,x=np.indices((N,N))
 weave=np.sin(x*2*np.pi/4.7+np.sin(y*.025)*.3)*np.sin(y*2*np.pi/5.5)
 warps=np.sin(y*2*np.pi/22.0) if cell==0 else 0
 light=11*broad+3.1*weave+1.6*noise+2.6*warps
 h=.48*weave+.17*noise+.34*broad
 # Cloth fibers subtly catch light, color variation from age but not dirt blobs.
 if cell==1:light+=1.2*np.sin(x*.31)
 dy,dx=np.gradient(h);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//4)*N;col=cell%4*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(out/'BowShell.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(out/'BowNormal.png')

from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/FoldingCampChair'
rng=np.random.default_rng(197608)
N=512
y,x=np.indices((N,N));y=y.astype(float);x=x.astype(float)
albedo=np.zeros((N*2,N*2,3),float);normal=np.zeros_like(albedo)
for cell,color in enumerate([(99,109,84),(108,73,53),(142,133,106),(72,76,58)]):
 broad=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 grain=rng.normal(0,1,(N,N));weave=np.sin(x*2*np.pi/5.6)*np.sin(y*2*np.pi/6.1)
 if cell==0:
  wear=np.exp(-((x-255)/175)**2-((y-250)/210)**2)
  h=.8*weave+.17*grain+.5*broad
  light=10*broad+4*weave+1.9*grain+8*wear
 elif cell==1:
  flecks=(rng.random((N,N))<.015)
  patches=np.array(Image.fromarray((rng.random((45,45))*255).astype('uint8')).resize((N,N),Image.Resampling.BICUBIC))/255
  h=.24*grain+.8*flecks+.7*broad
  light=20*broad+3*grain+18*flecks+12*np.maximum(0,patches-.7)
 elif cell==2:
  h=.25*grain+.65*broad;light=22*broad+3*grain+1.4*np.sin(y*.19)
 else:
  h=.4*weave+.15*grain+.4*broad
  light=15*broad+2.5*weave+2*grain
 dy,dx=np.gradient(h);nor=np.stack((-dx*.20,-dy*.20,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//2)*N;col=cell%2*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(root/'CampChairCloth.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(root/'CampChairNormal.png')

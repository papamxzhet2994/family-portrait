from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/PottedAloe'
rng=np.random.default_rng(197603)
N=256
albedo=np.zeros((N*2,N*4,3),float);normal=np.zeros_like(albedo)
# Dark mature aloe, mid-green blade, younger leaf, aged dark ceramic,
# pale olive teeth, granular soil, rim / clay, dry leaf detail.
for cell,color in enumerate([(65,99,68),(81,112,76),(97,127,83),(106,69,46),(123,139,92),(62,46,34),(132,90,58),(87,75,47)]):
 broad=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 noise=rng.normal(0,1,(N,N));y,x=np.indices((N,N));h=.18*noise+.35*broad
 light=18*broad+2*noise
 tint=0
 if cell<=2:
  # Fleshy leaf longitudinal wax sheen and pale mottled growth speckles,
  # subtle at camera size. Tips yellow only slightly with age.
  streak=3*np.sin(x*.12)+2*np.sin(x*.34)
  light+=streak
  fleck=(rng.random((N,N))<.035)
  fleck=np.asarray(Image.fromarray(np.uint8(fleck)*255).resize((N,N)).filter(__import__('PIL.ImageFilter',fromlist=['GaussianBlur']).GaussianBlur(.65)))/255
  tint=np.stack((fleck*22,fleck*20,fleck*11),axis=2)
  aged=(1-y/N)**6
  tint+=np.stack((aged*9,aged*4,-aged*7),axis=2)
  h+=.12*fleck
 elif cell==3:
  # Hand-thrown terracotta rings / tiny mineral salt stains near floor.
  light+=3*np.sin(y*.29)+2*np.sin(y*.68)+4*np.sin(x*.035)
  salt=(y/N)**8*np.maximum(0,broad+.1)*22
  tint=np.stack((salt*1.1,salt,salt*.8),axis=2)
  h+=.23*np.sin(y*.29)+.12*np.sin(y*.68)
 elif cell==5:
  coarse=np.asarray(Image.fromarray(rng.integers(0,255,(75,75),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
  light+=26*coarse+4*noise;h+=1.2*coarse+.45*noise
 dy,dx=np.gradient(h);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//4)*N;col=cell%4*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]+tint
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(root/'AloeShell.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(root/'AloeNormal.png')

import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[-1]);r=np.random.default_rng(998746);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(12,14));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(25,2));streak/=streak.std()
 coarse=gaussian_filter(r.normal(size=(N,N)),(6,7));coarse/=coarse.std()
 if i in (0,1):
  base=np.array([125,67,48] if i==0 else [58,82,80])
  edge=np.exp(-np.minimum(y,N-y)/32)
  scars=np.clip((edge*(coarse*.18+.56)+coarse*.11-.61)*2.5,0,.8)
  wav=np.sin(x*.13+np.sin(y*.015)*1.3+cloud*.3)
  c=(base+(grain*1.1+cloud*3+streak*2.7+wav*1.9)[...,None])*(1-scars[...,None])+np.array([135,105,73])*scars[...,None]
  metal=np.zeros_like(grain);smooth=69+grain*5+cloud*5
 elif i==2:
  rr=np.sqrt(((x-N*.5)/(N*.5))**2+((y-N*.5)/(N*.5))**2)
  edge=(np.clip(rr-.38,0,1)**1.5)
  # uneven age patina; softly darkened strike zone, shallow pores
  strikes=np.exp(-((x-N*.49)**2/6800+(y-N*.55)**2/9600))*(18+cloud*2.7+coarse*1.8)
  strikes+=np.exp(-((x-N*.59)**2/2200+(y-N*.34)**2/3400))*(8+coarse*1.4)
  patina=np.clip((coarse*.18+.20)*np.clip(rr-.56,0,.7),0,.23)*29
  c=np.array([178,161,125])+(grain*1.4+cloud*7-edge*19-strikes-patina)[...,None]
  metal=np.zeros_like(grain);smooth=52+grain*3+strikes*.28
 elif i==3:
  fibers=np.sin(x*.17+y*.45)*2.8+np.sin(x*.8+y*.22)*1.8
  c=np.array([148,130,96])+(grain*2.3+cloud*3.2+fibers)[...,None];metal=np.zeros_like(grain);smooth=34+grain*4
 elif i==4:
  c=np.array([127,109,66])+(grain*1.6+streak*3+cloud*4)[...,None];metal=179+grain*9;smooth=108+grain*8
 else:
  c=np.array([111,101,83])+grain[...,None]*2;metal=np.zeros_like(grain);smooth=70+grain*2
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i==2:
  for k in range(15):
   px,py=r.integers(140,365,2);length=int(r.integers(4,20))
   color=tuple(int(v) for v in np.clip(c[py,px]-r.uniform(4,9),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=color,width=1)
 if i in (0,1):
  for k in range(68):
   px,py=r.integers(25,N-34,2);length=int(r.integers(2,15))
   color=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,18]),0,255))
   d.line((int(px),int(py),int(px+r.integers(-2,3)),int(py+length)),fill=color,width=1)
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8)
 S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'DrumAlbedo.png')
Image.fromarray(S).save(out/'DrumSurface.png')

import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[-1]);r=np.random.default_rng(152870);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(10,18));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(30,2));streak/=streak.std()
 coarse=gaussian_filter(r.normal(size=(N,N)),(6,7));coarse/=coarse.std()
 edges=np.minimum.reduce([x,y,N-x,N-y]);edge=np.exp(-edges/26)
 if i in (0,1):
  base=np.array([78,98,101] if i==0 else [93,116,117])
  gain=grain*1.6+cloud*4.4+streak*2.7
  masks=np.clip((edge*(coarse*.20+.75)+coarse*.08-.68)*3.1,0,1)
  # damp floor oxidization and localized aged impact pitting
  floor=np.exp(-(N-y)/42);masks=np.maximum(masks,np.clip((floor*(.6+coarse*.25)-.25)*1.6,0,.7))
  c=(base+gain[...,None])*(1-masks[...,None])+np.array([88,61,44])*masks[...,None]
  rough=94+cloud*4-grain*2-masks*22;metal=40+70*masks
 elif i==2:c=np.clip(np.array([25,30,29])+grain[...,None]*2,0,255);rough=65+grain*3;metal=55+grain*2
 elif i==3:c=np.array([104,106,98])+grain[...,None]*3+streak[...,None]*6;rough=122+grain*8;metal=210+grain*3
 else:c=np.array([148,133,100])+grain[...,None]*2+cloud[...,None]*4;rough=38+grain*2;metal=np.zeros_like(grain)
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i<2:
  for k in range(65):
   px,py=r.integers(30,N-34,2);length=int(r.integers(2,20))
   if k%4==0:d.line((int(px),int(py),int(px+r.integers(-2,3)),int(py+length)),fill=(104,106,95),width=1)
   else:d.line((int(px),int(py),int(px+r.integers(-2,3)),int(py+length)),fill=(65,73,71),width=1)
 if i==4:
  d.line((160,245,350,245),fill=(83,75,60),width=4);d.line((196,272,312,272),fill=(91,80,65),width=3)
 yy=(1-i//3)*N;xx=(i%3)*N
 A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8)
 S[yy:yy+N,xx:xx+N,3]=np.clip(rough,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'LockerAlbedo.png')
Image.fromarray(S).save(out/'LockerSurface.png')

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
 if i in (0,1,2):
  base=np.array([[164,156,132],[52,68,67],[86,125,133]][i])
  if i==0:
   edge=np.exp(-(N-y)/42);edge2=np.exp(-y/26)
   dark=edge*(12+coarse*2)+edge2*(6+coarse*2)
   c=base+(cloud*2.6+grain*1.0+streak*1.5-dark)[...,None]
   smooth=163+grain*4-cloud*4;metal=np.zeros_like(grain)
  elif i==1:
   edge=np.exp(-np.minimum(y,N-y)/30)
   c=base+(cloud*3+grain*1.4+streak*2.5+edge*4)[...,None];smooth=157+grain*6;metal=np.zeros_like(grain)
  else:
   rr=np.sqrt(((x-N*.5)/(N*.5))**2+((y-N*.5)/(N*.5))**2)
   c=base+(cloud*3.1+grain*1.1+coarse*2-np.clip(rr-.68,0,.7)*14)[...,None];smooth=171+grain*4-cloud*4;metal=np.zeros_like(grain)
  # Small irregular chips: enamel breaks at stressed rim edges, exposed dark steel flecks,
  # no excessive destruction. Separate metallic/smoothness map follows exposed substrate.
  tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile);chipmask=Image.new('L',(N,N));ch=ImageDraw.Draw(chipmask)
  if i==0:centers=[(83,46,8),(302,38,10),(430,466,10),(185,480,8),(365,243,4),(92,282,3)]
  elif i==1:centers=[(70,80,6),(273,212,7),(392,430,8),(128,350,3),(451,124,4)]
  else:centers=[(75,144,6),(438,351,7),(300,70,3),(130,380,4)]
  for px,py,rr in centers:
   pts=[]
   for k in range(9):
    a=k*2*np.pi/9;rad=rr*r.uniform(.65,1.35);pts.append((int(px+rad*np.cos(a)),int(py+rad*.6*np.sin(a))))
   d.polygon(pts,fill=(73,57,44) if i==0 else (50,47,39))
   ch.polygon(pts,fill=160)
   pts2=[(int(px+(q[0]-px)*.65),int(py+(q[1]-py)*.62)) for q in pts]
   d.polygon(pts2,fill=(104,106,99));ch.polygon(pts2,fill=210)
  for k in range(34):
   px,py=r.integers(30,N-40,2);length=int(r.integers(2,13));col=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,14]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=col,width=1)
  m=np.asarray(chipmask);metal=np.maximum(metal,m);smooth=np.where(m>0,105+grain*7,smooth)
 elif i==3:
  c=np.array([120,120,112])+(grain*1.7+streak*3+cloud*3)[...,None];metal=209+grain*8;smooth=132+grain*6;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 elif i==4:
  c=np.array([44,40,35])+(grain*1.7+cloud*2+streak*2)[...,None];metal=np.zeros_like(grain);smooth=115+grain*6;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 else:
  c=np.array([111,101,83])+grain[...,None]*2;metal=np.zeros_like(grain);smooth=70+grain*2;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8);S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'PotAlbedo.png')
Image.fromarray(S).save(out/'PotSurface.png')

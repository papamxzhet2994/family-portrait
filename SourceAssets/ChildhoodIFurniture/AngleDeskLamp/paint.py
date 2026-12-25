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
  base=np.array([[101,128,110],[61,80,74]][i])
  c=base+(cloud*3+grain*1.1+streak*1.3)[...,None];smooth=137+grain*4-cloud*4;metal=np.zeros_like(grain)
  tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile);chipmask=Image.new('L',(N,N));ch=ImageDraw.Draw(chipmask)
  centers=[(62,60,8),(302,34,8),(432,463,9),(185,480,8),(365,243,3),(92,282,3)] if i==0 else [(70,80,5),(273,212,7),(392,430,8),(128,350,3)]
  for px,py,rr in centers:
   pts=[]
   for k in range(9):
    a=k*2*np.pi/9;rad=rr*r.uniform(.65,1.35);pts.append((int(px+rad*np.cos(a)),int(py+rad*.6*np.sin(a))))
   d.polygon(pts,fill=(61,52,40));ch.polygon(pts,fill=160)
   pts2=[(int(px+(q[0]-px)*.65),int(py+(q[1]-py)*.62)) for q in pts]
   d.polygon(pts2,fill=(112,111,101));ch.polygon(pts2,fill=210)
  for k in range(26):
   px,py=r.integers(30,N-40,2);length=int(r.integers(2,12))
   col=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,12]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=col,width=1)
  m=np.asarray(chipmask);metal=np.maximum(metal,m);smooth=np.where(m>0,100+grain*7,smooth)
 elif i==2:
  c=np.array([170,164,143])+(grain*1.0+streak*2.7+cloud*3)[...,None];metal=80+grain*3;smooth=132+grain*6;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 elif i==3:
  c=np.array([43,41,38])+(grain*1.5+cloud*2+streak*2)[...,None];metal=np.zeros_like(grain);smooth=69+grain*6;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 elif i==4:
  c=np.array([204,194,163])+(grain*.7+cloud*2)[...,None];metal=np.zeros_like(grain);smooth=94+grain*3;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 else:
  c=np.array([111,101,83])+grain[...,None]*2;metal=np.zeros_like(grain);smooth=70+grain*2;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8);S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'LampAlbedo.png')
Image.fromarray(S).save(out/'LampSurface.png')

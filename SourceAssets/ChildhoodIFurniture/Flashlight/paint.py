"""Worn red anodized metal, rubber, reflector and bulb surfaces; no emission."""
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[1]);r=np.random.default_rng(998746);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(12,14));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(25,2));streak/=streak.std()
 coarse=gaussian_filter(r.normal(size=(N,N)),(6,7));coarse/=coarse.std()
 if i==0:
  edge=np.exp(-np.minimum(y,N-y)/23)
  c=np.array([137,68,54])+(cloud*4+grain*1.1+streak*2.7+edge*6)[...,None];smooth=129+grain*6-cloud*4;metal=73+grain*4
  tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile);chipmask=Image.new('L',(N,N));ch=ImageDraw.Draw(chipmask)
  for px,py,rr in [(62,60,6),(302,34,8),(432,463,8),(185,480,6),(365,243,3),(92,282,3)]:
   pts=[]
   for k in range(9):
    a=k*2*np.pi/9;rad=rr*r.uniform(.65,1.35);pts.append((int(px+rad*.6*np.cos(a)),int(py+rad*1.2*np.sin(a))))
   d.polygon(pts,fill=(70,55,47));ch.polygon(pts,fill=160)
   pts2=[(int(px+(q[0]-px)*.65),int(py+(q[1]-py)*.62)) for q in pts]
   d.polygon(pts2,fill=(121,119,108));ch.polygon(pts2,fill=215)
  for k in range(35):
   px,py=r.integers(30,N-40,2);length=int(r.integers(2,15));col=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,14]),0,255));d.line((int(px),int(py),int(px+r.integers(-2,3)),int(py+length)),fill=col,width=1)
  m=np.asarray(chipmask);metal=np.maximum(metal,m);smooth=np.where(m>0,105+grain*7,smooth)
 elif i==1:
  c=np.array([46,45,42])+(grain*1.9+cloud*2.8+streak*1.7)[...,None];metal=18+grain*3;smooth=80+grain*6;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 elif i==2:
  c=np.array([163,164,151])+(grain*1.0+streak*2.3+cloud*2)[...,None];metal=208+grain*4;smooth=207+grain*4;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 elif i==3:
  c=np.array([37,37,35])+(grain*1.5+cloud*2)[...,None];metal=np.zeros_like(grain);smooth=69+grain*6;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 elif i==4:
  c=np.array([199,187,154])+(grain*.7+cloud*1.7)[...,None];metal=np.zeros_like(grain);smooth=113+grain*3;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 else:
  c=np.array([111,101,83])+grain[...,None]*2;metal=np.zeros_like(grain);smooth=70+grain*2;tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8))
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8);S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'FlashlightAlbedo.png')
Image.fromarray(S).save(out/'FlashlightSurface.png')

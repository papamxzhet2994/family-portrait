import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[-1]);r=np.random.default_rng(998746);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(13,15));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(2,30));streak/=streak.std()
 edge=np.exp(-np.minimum.reduce([x,y,N-x,N-y])/20)
 if i==0:
  c=np.array([44,47,45])+(grain*1.5+cloud*3+edge*8)[...,None];metal=np.zeros_like(grain);smooth=69+grain*5
 elif i==1:
  c=np.array([125,128,119])+(streak*4+grain*1.6+cloud*4+edge*6)[...,None];metal=85+grain*5;smooth=135+streak*5
 elif i==2:
  c=np.array([34,39,38])+(grain*1.5+cloud*2+edge*5)[...,None];metal=28+grain*5;smooth=89+grain*7
 elif i==3:
  weave=np.sin(x*np.pi/2)*np.sin(y*np.pi/2)
  c=np.array([18,21,20])+(weave*4+grain*2+cloud*1.2)[...,None];metal=np.zeros_like(grain);smooth=42+grain*3
 elif i==4:
  glow=np.exp(-((x-N*.4)**2+(y-N*.4)**2)/25000)
  c=np.stack([23+glow*10,37+glow*21,35+glow*20],axis=2);metal=20+grain*1;smooth=177+glow*15
 else:
  c=np.array([52,61,53])+grain[...,None]*1.3+cloud[...,None]*2;metal=28+grain*2;smooth=91+grain*3
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i in (0,1,2):
  for k in range(65):
   px,py=r.integers(30,N-40,2);length=int(r.integers(2,20))
   color=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,12]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=color,width=1)
 if i==4:
  # View through smoked perspex: two fine spool rings and dark tape belt. Keep restrained.
  d.rounded_rectangle((24,25,488,242),radius=15,fill=(32,44,40),outline=(57,68,60),width=4)
  d.rounded_rectangle((49,81,463,188),radius=19,fill=(29,36,32),outline=(51,57,51),width=3)
  for cx in (155,357):
   d.ellipse((cx-48,86,cx+48,182),fill=(43,49,41),outline=(70,75,60),width=3)
   d.ellipse((cx-23,111,cx+23,157),fill=(23,31,27),outline=(88,88,67),width=2)
   for k in range(6):
    a=k*np.pi/3;xx=cx+15*np.cos(a);yy0=134+15*np.sin(a)
    d.line((cx,134,xx,yy0),fill=(89,90,69),width=3)
  d.line((155,86,357,86),fill=(19,26,23),width=4)
  d.line((155,182,357,182),fill=(19,26,23),width=4)
 if i==5:
  font='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
  f=ImageFont.truetype(font,24);f2=ImageFont.truetype(font,17)
  # upper image section is positive-v analog dial range.
  d.rectangle((15,18,498,202),fill=(45,68,61))
  for k in range(17):
   xx=30+28*k;hh=35 if k%4==0 else 17
   d.line((xx,111,xx,111+hh),fill=(166,172,137),width=2)
  for k,t in enumerate(('88','92','96','100','108')):
   d.text((30+k*112,80),t,font=f2,fill=(178,182,147),anchor='mm')
  d.line((312,48,312,157),fill=(155,74,54),width=4)
  d.text((256,44),'ЧМ · FM',font=f2,anchor='mm',fill=(167,176,145))
  d.text((256,322),'СТЕРЕО · 2×3 ВТ',font=f,anchor='mm',fill=(185,183,159))
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8);S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'BoomboxAlbedo.png')
Image.fromarray(S).save(out/'BoomboxSurface.png')

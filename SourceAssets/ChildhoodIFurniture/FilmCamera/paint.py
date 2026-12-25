import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[-1]);r=np.random.default_rng(358922);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(13,15));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(2,30));streak/=streak.std()
 # pebble leatherette: random grain, recessed cellular outline from Voronoi approximation
 if i==0:
  pebbles=gaussian_filter(r.random((N,N)),1.9);pebbles=(pebbles-pebbles.mean())/pebbles.std()
  leather=np.tanh(pebbles*1.6)*6+grain*1.2
  edge=np.exp(-np.minimum.reduce([x,y,N-x,N-y])/19)
  c=np.array([34,33,30])+(leather+cloud*3+edge*8)[...,None];metal=np.zeros_like(grain);smooth=51+grain*5
 elif i==1:
  edge=np.exp(-np.minimum.reduce([x,y,N-x,N-y])/22)
  c=np.array([145,133,111])+(streak*5+grain*1.9+cloud*3+edge*6)[...,None];metal=192+grain*5;smooth=135+streak*5
 elif i==2:
  c=np.array([37,40,38])+(grain*1.4+streak*3+cloud*2)[...,None];metal=92+grain*5;smooth=91+grain*7
 elif i==3:
  rr=np.sqrt(((x-N*.5)/(N*.5))**2+((y-N*.5)/(N*.5))**2)
  glow=np.exp(-((x-N*.39)**2+(y-N*.40)**2)/5600)
  c=np.stack([15+glow*14+rr*3,27+glow*40+rr*8,26+glow*44+rr*12],axis=2);metal=22+grain*1;smooth=218+glow*15
 else:
  c=np.array([78,71,55])+grain[...,None]*1.7+cloud[...,None]*2;metal=73+grain*2;smooth=102+grain*3
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i in (0,1,2):
  for k in range(35):
   px,py=r.integers(30,N-40,2);length=int(r.integers(2,24))
   color=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,12]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=color,width=1)
 if i==4:
  font='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
  f=ImageFont.truetype(font,70);f2=ImageFont.truetype(font,38)
  d.text((N/2,N*.47),'СВЕТ',font=f,anchor='mm',fill=(185,170,134));d.text((N/2,N*.65),'35 ММ',font=f2,anchor='mm',fill=(161,152,126))
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8);S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'CameraAlbedo.png')
Image.fromarray(S).save(out/'CameraSurface.png')

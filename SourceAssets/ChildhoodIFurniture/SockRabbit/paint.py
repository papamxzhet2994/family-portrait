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
 if i in (0,1,2,5):
  # Flattened V-shaped knitted stitch texture, irregular thread rows and subtle pilling.
  sx=((x+2.25*np.sin(y*.035))%9)-4.5;sy=((y+1.5*np.sin(x*.027))%9)-4.5
  strand=np.exp(-((np.abs(sx)-.54*(4.5-sy))**2)/1.8)
  cross=(np.sin(x*1.35+y*.26)+np.sin(y*1.4-x*.19))*.65
  fibers=strand*6+cross*1.5+grain*1.7
  base=np.array([[107,143,134],[132,102,76],[154,158,132],[0,0,0],[0,0,0],[164,145,111]][i])
  stains=np.clip((coarse*.12+.22)*np.maximum(0,(np.sqrt(((x-N*.5)/(N*.5))**2+((y-N*.5)/(N*.5))**2)-.45)),0,.28)
  c=base+(cloud*5+streak*2.7+fibers-stains*27)[...,None]
  metal=np.zeros_like(grain);smooth=30+grain*3
 elif i==3:
  c=np.array([49,45,38])+(grain*1.6+streak*2+cloud*3)[...,None];metal=np.zeros_like(grain);smooth=65+grain*3
 else:
  c=np.array([132,67,53])+(grain*2+cloud*4+np.sin(x*.8+y*.22)*2)[...,None];metal=np.zeros_like(grain);smooth=34+grain*3
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i in (0,1,2,5):
  for k in range(85):
   px,py=r.integers(25,N-34,2);length=int(r.integers(1,7))
   color=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-8,10]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=color,width=1)
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,0]=np.clip(metal,0,255).astype(np.uint8);S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'RabbitAlbedo.png')
Image.fromarray(S).save(out/'RabbitSurface.png')

import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[-1]);r=np.random.default_rng(550821);N=512
A=np.zeros((N*2,N*2,3),np.uint8);S=np.zeros((N*2,N*2,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(4):
 noise=gaussian_filter(r.normal(size=(N,N)),(2,27));noise/=noise.std()
 broad=gaussian_filter(r.normal(size=(N,N)),(15,35));broad/=broad.std()
 waves=np.sin(y*.14 + np.sin(x*.014)*1.8 + broad*.54)+.33*np.sin(y*.43+noise*.65)
 fine=r.normal(0,1,(N,N));edge=np.minimum.reduce([x,y,N-1-x,N-1-y]);w=np.exp(-edge/26)*(0.65+0.35*np.clip(noise,0,1))
 if i==0:base=np.array([137,103,63]);gain=waves*5+noise*5+broad*4+fine*2+w*10
 elif i==1:
  base=np.array([78,105,87]);grain=waves*2.7+noise*3.1+broad*2.6+fine*1.6
  worn=np.clip((w*(broad*.13+.72)+noise*.032-.25)*2,0,1)
  gain=grain
 elif i==2:base=np.array([52,40,29]);gain=noise*2+fine*1.2
 else:base=np.array([149,109,66]);gain=waves*6+noise*3+fine*2
 c=np.clip(base+gain[...,None],0,255)
 if i==1:c=c*(1-worn[...,None])+np.array([132,101,64])*worn[...,None]
 tile=Image.fromarray(c.astype(np.uint8));d=ImageDraw.Draw(tile)
 if i<2:
  for k in range(44):
   px,py=r.integers(30,N-40,2);length=int(r.integers(3,27));color=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-14,12]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=color,width=1)
 yy=(1-i//2)*N;xx=(i%2)*N
 A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,3]=np.clip(75+broad*5+fine*2-w*10+(8 if i==0 else 0),0,255).astype(np.uint8)
Image.fromarray(A).save(out/'StoolAlbedo.png')
Image.fromarray(S).save(out/'StoolSurface.png')

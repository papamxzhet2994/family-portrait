"""All artwork is procedural except the exact original drawing crop from the game's approved legacy atlas."""
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[1]);atlas=Path(__file__).with_name('LegacyDrawing.png')
legacy=Image.open(atlas).convert('RGB');r=np.random.default_rng(998746);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(12,14));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(25,2));streak/=streak.std()
 coarse=gaussian_filter(r.normal(size=(N,N)),(6,7));coarse/=coarse.std()
 edge=np.exp(-np.minimum.reduce([x,y,N-x,N-y])/22)
 if i==0:
  weave=(np.sin(x*2.6)+np.sin(y*2.6))*1.8
  c=np.array([112,55,47])+(grain*1.6+cloud*4+weave+edge*(8+coarse*2))[...,None];smooth=44+grain*3
 elif i==1:
  long=np.sin(y*1.5+np.sin(x*.021)*.7)*1.8+np.sin(y*.57+streak*.4)*2.5
  bands=np.maximum(0,np.cos(y*.24+np.sin(x*.016)*.35))**12
  long-=bands*(9+cloud*1.7)
  c=np.array([174,155,122])+(grain*1.1+cloud*3+long+streak*2-edge*7)[...,None];smooth=36+grain*3
 elif i==2:
  # Exact drawing, same colors and figures, map directly from original crop; no invented writing.
  art=np.array(legacy.resize((N,N),Image.Resampling.LANCZOS)).astype(float)
  c=art+(grain*1.4+cloud*2.5-edge*8+9)[...,None];smooth=31+grain*3
 elif i==3:
  c=np.array([177,159,123])+(grain*1.1+cloud*3+coarse*2-edge*9)[...,None];smooth=31+grain*3
 elif i==4:
  wood=np.sin(y*.08+np.sin(x*.016)*1.6+cloud*.5)*3+streak*1.8
  c=np.array([157,118,69])+(grain*1.4+cloud*3+wood+edge*4)[...,None];smooth=64+grain*5
 else:
  c=np.array([43,41,38])+(grain*1.5+cloud*2)[...,None];smooth=71+grain*5
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i==3:
  # Blank ruled paper only; no new story text or symbols.
  for yy in range(48,N-26,33):
   d.line((27,yy,N-27,yy),fill=(143,148,125),width=1)
  d.line((70,28,70,N-28),fill=(164,114,100),width=2)
 if i in (0,1,3,4):
  for k in range(35):
   px,py=r.integers(25,N-34,2);length=int(r.integers(2,12))
   col=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,12]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=col,width=1)
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'DiaryAlbedo.png')
Image.fromarray(S).save(out/'DiarySurface.png')

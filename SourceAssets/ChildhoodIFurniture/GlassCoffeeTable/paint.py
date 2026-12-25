"""Deterministic original 1024px worn walnut / mahogany / brass atlas."""
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np
import sys
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True)
N=512;rng=np.random.default_rng(9070991); y,x=np.mgrid[0:N,0:N]/N
A=np.zeros((N*2,N*2,3),np.uint8);B=np.zeros((N*2,N*2,4),np.uint8)
def noise(a,b):
 return np.asarray(Image.fromarray(np.uint8(rng.random((b,a))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for i,base in enumerate([(119,78,50),(82,54,38),(137,95,58),(112,101,70)]):
 if i<3:
  bend=y+.015*np.sin(7*x+4*y)+.024*noise(4,11)+.017*noise(11,14)
  for cx,cy in [(0.23,.57),(.78,.32)]: bend+=.025*np.tanh((y-cy)/.035)*np.exp(-((x-cx)/.22)**2-((y-cy)/.075)**2)
  strips=np.asarray(Image.fromarray(np.uint8(rng.random((245,6))*255)).resize((N,N),Image.Resampling.BICUBIC),float)/255-.5
  lines=strips[np.clip((bend*(N-1)).astype(int),0,N-1),np.arange(N)[None,:]]
  edge=(np.exp(-60*np.minimum(y,1-y))+.5*np.exp(-56*np.minimum(x,1-x))) * (0.7+.8*noise(24,16))
  wear=11*edge+7*noise(50,65)+14*noise(5,5)+18*lines+9*noise(14,230)-32*np.maximum(0,noise(12,290)-.22)
  rgb=np.clip(np.array(base)[None,None,:]+wear[:,:,None]*np.array([1.,.75,.48]),0,255); smooth=np.clip(117+30*noise(24,30)+12*edge,70,169);metal=np.zeros((N,N))
 else:
  wear=15*noise(6,7)+20*noise(44,40)+11*noise(120,120)
  rgb=np.clip(np.array(base)[None,None,:]+wear[:,:,None]*np.array([1.,.86,.55]),0,255);smooth=np.clip(142+48*noise(40,40),95,201);metal=np.full((N,N),165)
 tile=Image.fromarray(np.uint8(rgb)).convert('RGBA');d=ImageDraw.Draw(tile,'RGBA')
 for _ in range(60 if i<3 else 32):
  a,b=rng.integers(10,N-12,2);ln=int(rng.integers(2,27));d.line((a,b,min(a+ln,N-2),b+int(rng.integers(-2,3))),fill=(164,125,94,int(rng.integers(8,29))),width=1)
 ox=(i%2)*N;oy=(i//2)*N;A[oy:oy+N,ox:ox+N]=np.asarray(tile.convert('RGB'));B[oy:oy+N,ox:ox+N,0]=metal;B[oy:oy+N,ox:ox+N,3]=smooth
Image.fromarray(A).save(out/'CoffeeWalnut.png');Image.fromarray(B).save(out/'CoffeeSurface.png')

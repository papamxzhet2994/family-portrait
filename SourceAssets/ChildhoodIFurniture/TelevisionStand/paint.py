"""Original 1k atlas: figured honey walnut veneer, polished end-grain edges,
dark smoked walnut side cheeks and satin brass/rubber. R/A surface map."""
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import math,sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(5507618)
y,x=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3),np.uint8);B=np.zeros((N*2,N*2,4),np.uint8)
def noise(sx,sy):
 im=Image.fromarray(np.uint8(rng.random((sy,sx))*255))
 return np.array(im.resize((N,N),Image.Resampling.BICUBIC))/255-.5
for idx,base in enumerate([(126,91,62),(92,61,40),(102,71,48),(117,105,78)]):
 if idx<3:
  # nonperiodic fiber fields; local bent grain drifts around two shallow knots.
  grain=y+.025*noise(4,11)+.017*noise(9,18)+.012*np.sin(6*x+4*y)
  for cx,cy,r in [(0.23,.54,.07),(.78,.28,.05)]:
   grain+=.023*np.tanh((y-cy)/.045)*np.exp(-((x-cx)/(r*2.7))**2-((y-cy)/(r*1.6))**2)
  strip=np.asarray(Image.fromarray(np.uint8(rng.random((255,7))*255)).resize((N,N),Image.Resampling.BICUBIC),float)/255-.5
  idxs=np.clip((grain*(N-1)).astype(int),0,N-1)
  fibers=strip[idxs,np.arange(N)[None,:]]
  pores=np.maximum(0,(noise(12,250)-.20))
  tone=20*fibers+9*noise(15,100)+14*noise(7,7)+7*noise(35,42)-27*pores
  edge=np.exp(-np.minimum(y,1-y)*60)+.55*np.exp(-np.minimum(x,1-x)*56)
  edge*=.7+.7*noise(22,16)
  tone+=5*edge
  if idx==0:
   # faint faded sheen where an old CRT once sat; no permanent silhouette.
   tone+=6*np.exp(-((x-.19)/.23)**2-((y-.7)/.40)**2)-3*np.exp(-((x-.65)/.30)**2-((y-.35)/.31)**2)
  rgb=np.clip(np.array(base)[None,None,:]+tone[:,:,None]*np.array([1.,.79,.61]),0,255)
  smooth=np.uint8(np.clip((116 if idx==0 else 95)+23*noise(14,32)+13*edge-9*noise(50,90),62,155))
  metal=np.zeros((N,N),np.uint8)
 else:
  stain=24*noise(9,8)+15*noise(32,32)+8*noise(135,135)
  rgb=np.clip(np.array(base)[None,None,:]+stain[:,:,None]*np.array([1.,.85,.56]),0,255)
  smooth=np.uint8(np.clip(133+47*noise(48,48),75,175));metal=np.full((N,N),171,np.uint8)
 tile=Image.fromarray(np.uint8(rgb)).convert('RGBA')
 overlay=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(overlay,'RGBA')
 for k in range(44 if idx<3 else 32):
  xx=int(rng.uniform(9,N-9));yy=int(rng.uniform(9,N-9));ln=int(rng.uniform(3,27 if idx<3 else 10))
  d.line((xx,yy,min(N-1,xx+ln),yy+int(rng.uniform(-2,3))),fill=(168,130,87,int(rng.uniform(8,30))),width=1)
 tile=Image.alpha_composite(tile,overlay).convert('RGB')
 ox=(idx%2)*N;oy=(idx//2)*N; A[oy:oy+N,ox:ox+N]=np.asarray(tile)
 B[oy:oy+N,ox:ox+N,0]=metal;B[oy:oy+N,ox:ox+N,3]=smooth
Image.fromarray(A).save(out/'ConsoleAlbedo.png')
Image.fromarray(B).save(out/'ConsoleSurface.png')

"""Reproducible, original walnut/oak veneer atlas and packed URP smoothness."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(20261225)
y,x=np.mgrid[0:N,0:N].astype(float)/N
A=np.empty((2*N,2*N,3),np.uint8)
P=np.zeros((2*N,2*N,4),np.uint8)
def nd(sx,sy):
 return np.asarray(Image.fromarray((rng.random((sy,sx))*255).astype(np.uint8)).resize((N,N), Image.Resampling.BICUBIC)).astype(float)/255-.5
for i,(base,wear) in enumerate([((119,82,52),.8),((83,54,34),.6),((102,73,48),.5),((132,96,60),.8)]):
 # Distorted growth lines: no regular striping or screen-space dirt. Each face
 # samples only its own veneer tile with the real timber grain along its axis.
 shift=.034*nd(5,6)+.012*nd(8,18)
 # two offset knots and ripples are part of the wood, not stickers on it
 knotfield=np.zeros_like(x)
 for kx,ky,w,s in ((.22,.31,.16,.022),(.78,.72,.24,.017)):
  dx=(x-kx)/w;dy=(y-ky)/s
  knotfield+=.033*np.exp(-(dx*dx+dy*dy*.03)) * np.tanh(dy*.8)
 w=y+shift+knotfield
 streak=nd(15,100);fine=nd(40,310);broad=nd(4,27);cloud=nd(9,8)
 v=4.8*np.sin(2*np.pi*(37*w+1.5*nd(6,23)))+3.1*np.sin(2*np.pi*(93*w+nd(14,32)))
 shade=22*streak+8*fine+17*broad+16*cloud+v
 pore=np.maximum(nd(80,370)-.18,0);shade-=38*pore
 # uneven edge rub and faded varnish; no oversized geometric stains
 e=(np.exp(-np.minimum(y,1-y)*60)+.5*np.exp(-np.minimum(x,1-x)*55))*(.8+.65*nd(15,30))
 shade+=wear*7*e
 shade+=5*nd(22,31)
 # dust and a few very subtle ring/water marks on shelf surface only
 if i==0:
  shade-=7*np.exp(-((x-.59)/.32)**2-((y-.85)/.31)**2)
  rr=np.sqrt(((x-.34)/.11)**2+((y-.34)/.22)**2)
  shade-=3.5*np.exp(-((rr-1)/.07)**2)*(.6+nd(20,25))
 if i==2: shade-=6*np.exp(-((x-.65)/.30)**2-((y-.27)/.26)**2)
 rgb=np.array(base)[None,None,:]+shade[:,:,None]*np.array([1.0,.76,.55])
 tile=Image.fromarray(np.uint8(np.clip(rgb,0,255)))
 over=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(over,'RGBA')
 for k in range(45):
  xx=int(rng.uniform(12,N-40));yy=int(rng.uniform(12,N-12));ln=int(rng.uniform(3,27))
  d.line(((xx,yy),(xx+ln,yy+int(rng.uniform(-1.5,2)))),fill=(167,123,80,int(rng.uniform(17,41))),width=1)
 tile=Image.alpha_composite(tile.convert('RGBA'), over).convert('RGB')
 ox=(i%2)*N;oy=(i//2)*N
 A[oy:oy+N,ox:ox+N]=np.asarray(tile)
 sm=np.clip(87+15*nd(15,21)+12*nd(42,120)+22*e-14*pore,48,143)
 P[oy:oy+N,ox:ox+N,3]=np.uint8(sm)
Image.fromarray(A).save(out/'BookcaseAlbedo.png')
Image.fromarray(P).save(out/'BookcaseSurface.png')

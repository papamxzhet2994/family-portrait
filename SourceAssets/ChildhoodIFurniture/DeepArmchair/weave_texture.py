"""Generate original, restrained worn cloth/turned wood albedo and tangent
normal atlases. Pillow + numpy, deterministic; no external texture sources."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
N=512
rng=np.random.default_rng(814733)
x,y=np.meshgrid(np.arange(N)/N,np.arange(N)/N)
def noise(n):
 v=rng.random((n,n))
 return np.array(Image.fromarray((v*255).astype('uint8')).resize((N,N), Image.Resampling.BICUBIC),float)/255-.5
large=noise(7);med=noise(32);small=noise(125);grain=rng.uniform(-.5,.5,(N,N))
def color(base,shade):
 return np.clip(np.array(base)[None,None,:]+shade[:,:,None],0,255).astype(np.uint8)
def fabric(base,pattern=1):
 # Irregular woven threads; broad rubbed highlights and localized stains
 # are far stronger than per-pixel grain to remain visible in game.
 warp=sin(2*np.pi*(x*104+.06*med+.02*large))
 weft=sin(2*np.pi*(y*110+.06*med))
 weave=.48*warp+.46*weft+.23*warp*weft
 # Low-contrast old diamond damask, with very soft edge and broken dye.
 diag1=np.abs(np.sin(np.pi*(x*7+y*7+.06*large)))
 diag2=np.abs(np.sin(np.pi*(x*7-y*7+.06*med)))
 motif=(np.exp(-((diag1)/.17)**2)+np.exp(-((diag2)/.17)**2))*.5
 stains=np.exp(-(((x-.28)/.20)**2+((y-.72)/.25)**2))*-8+np.exp(-(((x-.77)/.22)**2+((y-.19)/.19)**2))*-9
 fade=np.exp(-(((x-.52)/.38)**2+((y-.48)/.25)**2))*8
 tint=large*16+med*7+small*4+grain*3+weave*4+stains+fade
 tint+=pattern*(motif-.35)*10
 h=weave*.10+small*.018+motif*.015
 return color(base,tint),h
def sin(t):return np.sin(t)
a0,h0=fabric((113,53,47),1)
a1,h1=fabric((124,114,82),.28)
# Curved feathered wood grain, low sheen rather than orange varnish.
lines=np.sin(2*np.pi*(x*17+.9*med+.8*large))
fine=np.sin(2*np.pi*(x*55+1.6*med))
wood=large*17+med*8+grain*2+lines*4+fine*2
a2,h2=color((72,49,32),wood),lines*.025+fine*.013
a3,h3=fabric((92,48,42),0)
# Quadrants are bottom-left indexed in UV; Pillow rows are top-left indexed.
atlas=np.zeros((N*2,N*2,3),np.uint8);normal=np.zeros_like(atlas)
for i,(c,h) in enumerate(((a0,h0),(a1,h1),(a2,h2),(a3,h3))):
 col=i%2; row=1-i//2
 # Embed thread relief in tangent-space normals (green uses UV v, i.e. -image y).
 dy,dx=np.gradient(h)
 vec=np.stack([-dx*2.5,dy*2.5,np.ones_like(h)],axis=-1)
 vec/=np.linalg.norm(vec,axis=-1,keepdims=True)
 norm=np.clip((vec*.5+.5)*255,0,255).astype('uint8')
 atlas[row*N:(row+1)*N,col*N:(col+1)*N]=c
 normal[row*N:(row+1)*N,col*N:(col+1)*N]=norm
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/DeepArmchair')
Image.fromarray(atlas).save(out/'ArmchairCloth.png',optimize=True)
Image.fromarray(normal).save(out/'ArmchairNormal.png',optimize=True)

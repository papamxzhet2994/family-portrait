"""Original 4×2 handmade wooden train atlas: worn mint, deep green, yellow, brick-red, dark walnut, charcoal and raw wood."""
from PIL import Image,ImageDraw
import numpy as np,sys
from pathlib import Path
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41322);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*4,3),np.uint8);S=np.zeros((N*2,N*4,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(100,132,86),(63,88,55),(178,132,57),(147,57,43),(83,58,43),(47,43,35),(158,112,62),(68,47,32)]):
 w=Y+noise(4,8)*.055+noise(11,31)*.018
 pattern=np.interp((w%1).ravel(),np.linspace(0,1,240),rng.normal(0,1,240)).reshape(N,N)
 grain=(1.9 if t in [0,1,2,3,5] else 4.0)*pattern
 tone=8*noise(10,9)+7*noise(25,60)+4*noise(145,160)+grain+9*noise(5,90)
 edge=np.exp(-np.minimum(Y,1-Y)*47)+np.exp(-np.minimum(X,1-X)*47)
 tone+=5*edge;rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.72],0,255)
 if t in [0,1,2,3,5]:
  grain2=13*noise(22,22)+5*noise(125,130)
  chip=np.clip((grain2-5)/10,0,.68)*np.clip(edge*1.6,0,1)
  rgb=rgb*(1-chip[:,:,None])+chip[:,:,None]*np.array([152,111,66])
 smooth=(111 if t<4 else 88)+21*noise(20,25)
 im=Image.fromarray(np.uint8(rgb));marks=Image.new('RGBA',(N,N));q=ImageDraw.Draw(marks,'RGBA')
 for i in range(75 if t<4 else 42):
  x=int(rng.uniform(14,493));y=int(rng.uniform(13,490));length=int(rng.uniform(3,27));off=int(rng.uniform(-2,3))
  q.line((x,y,min(505,x+length),y+off),fill=(191,157,99,int(rng.uniform(10,41))),width=1)
 im=Image.alpha_composite(im.convert('RGBA'),marks).convert('RGB')
 ox=t%4*N;oy=t//4*N;A[oy:oy+N,ox:ox+N]=np.asarray(im)
 S[oy:oy+N,ox:ox+N,0]=0
 S[oy:oy+N,ox:ox+N,3]=np.uint8(np.clip(smooth,50,195))
Image.fromarray(A).save(out/'TrainAlbedo.png')
Image.fromarray(S).save(out/'TrainSurface.png')

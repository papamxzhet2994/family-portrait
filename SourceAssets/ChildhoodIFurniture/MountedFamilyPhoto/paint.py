"""Original seeded aged walnut molding, archival paper mat and rear board atlas."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/MountedFamilyPhoto');rng=np.random.default_rng(51578)
N=256;y,x=np.mgrid[0:N,0:N];u=x/N;v=y/N
A=Image.new('RGB',(1024,512));S=Image.new('RGBA',(1024,512))
for i,base in enumerate([(76,47,32),(51,31,22),(95,63,40),(184,165,128),(104,83,56),(97,81,56),(63,60,54),(68,53,39)]):
 # fine woodgrain follows the rail; slightly undulating nonperiodic bands.
 c=np.asarray(Image.fromarray(np.uint8(rng.random((8,8))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
 g=np.zeros((N,N))
 for j,f in enumerate((5,11,19,32,49,73,109)):
  ph=rng.uniform(0,6.28);g+=np.sin(2*np.pi*(f*v+.17*np.sin(u*(4+j*.65)+ph)+.09*np.sin(u*11+ph))+ph)*(6.0/(1+j*.35))
 if i in (0,1,2):g=g*.70+c*11+rng.normal(0,.9,(N,N))
 else:g=c*5+rng.normal(0,1.3,(N,N))
 pic=np.zeros((N,N,3));pic[:]=base;pic+=g[:,:,None]*np.array([1.15,.85,.58]) if i<3 else g[:,:,None]
 if i==3:
  # age of matte paper without dirty marks across the portrait itself
  d=np.minimum.reduce([x,y,N-1-x,N-1-y]);pat=np.exp(-d/12)*(5+4*c);pic-=pat[:,:,None]
 if i in (0,1,2,4,7):
  mask=Image.new('L',(N,N));dr=ImageDraw.Draw(mask)
  for n in range(10):
   cx,cy=map(int,rng.integers(8,N-25,2));ln=int(rng.integers(8,21));dr.line((cx,cy,cx+ln,cy+int(rng.integers(-2,3))),fill=int(rng.integers(22,65)),width=1)
  s=np.asarray(mask.filter(ImageFilter.GaussianBlur(.35)))/255;pic=pic*(1-s[:,:,None])+np.array([157,111,66])*s[:,:,None]
  smooth=np.clip(100+g*.65-s*30,40,130)
 else:smooth=np.clip(64+g*.55,25,100)
 metal=0
 if i==5:metal=150;smooth=np.clip(115+g*.6,65,136)
 if i==6:metal=180;smooth=np.clip(124+g*.6,65,145)
 loc=((i%4)*N,(1-i//4)*N);A.paste(Image.fromarray(np.uint8(np.clip(pic,0,255))),loc)
 pack=np.zeros((N,N,4),dtype=np.uint8);pack[:,:,0]=metal;pack[:,:,3]=np.uint8(smooth);S.paste(Image.fromarray(pack),loc)
A.save(out/'FrameWalnut.png');S.save(out/'FrameSurface.png')

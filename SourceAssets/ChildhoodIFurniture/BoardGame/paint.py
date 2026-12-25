"""Original seeded old checkered family board: marquetry and lathed wooden pieces."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/BoardGame');rng=np.random.default_rng(81451)
A=Image.new('RGB',(2048,1024));S=Image.new('RGBA',(2048,1024))
def grain(N,turn=False):
 y,x=np.mgrid[0:N,0:N];u=x/N;v=y/N;g=np.zeros((N,N));q=u if turn else v;p=v if turn else u
 for j,f in enumerate((5,11,19,32,49,73,109,137)):
  ph=rng.uniform(0,6.28);g+=np.sin(2*np.pi*(f*q+.12*np.sin(p*(5+j*.7)+ph)+.1*np.sin(p*11+ph))+ph)*(6.0/(1+j*.35))
 coarse=np.asarray(Image.fromarray(np.uint8(rng.random((8,8))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
 return .63*g+coarse*9+rng.normal(0,1.1,(N,N))
def insert(pic,smooth,p):
 arr=np.uint8(np.clip(pic,0,255));A.paste(Image.fromarray(arr),p)
 pack=np.zeros((*smooth.shape,4),dtype=np.uint8);pack[:,:,3]=np.uint8(np.clip(smooth,0,255));S.paste(Image.fromarray(pack),p)
N=1024;img=np.zeros((N,N,3),float);smooth=np.zeros((N,N));k=N//8
for row in range(8):
 for col in range(8):
  dark=(row+col)%2==1 # legacy (-X,-Y) / (+X,+Y) are burgundy
  base=np.array([133,64,53] if dark else [175,138,96],float)
  base+=rng.uniform(-5,5)
  # Grain direction alternates between neighboring veneer tiles, not a flat dyed grid.
  g=grain(k,turn=bool((row*3+col)%2));y,x=np.mgrid[0:k,0:k];d=np.minimum.reduce([x,y,k-1-x,k-1-y]);edge=np.exp(-d/.75)*25
  v=np.zeros((k,k,3));v[:]=base;v+=g[:,:,None]*np.array([.92,.76,.62]);v-=edge[:,:,None]
  # Muted small rubbed patch and sparse localized scratches on four out of 64 tiles.
  if (row,col) in ((1,6),(4,1),(6,4),(2,2)):
   cx,cy=map(int,rng.integers(25,103,2));rub=np.exp(-((x-cx)**2+(y-cy)**2)/560)*.25
   v=v*(1-rub[:,:,None])+np.array([176,137,94])*rub[:,:,None]
   scratch=Image.new('L',(k,k));d0=ImageDraw.Draw(scratch);d0.line((max(5,cx-18),cy,max(6,cx+13),cy-5),fill=45,width=1);scr=np.asarray(scratch.filter(ImageFilter.GaussianBlur(.35)))/255;v=v*(1-scr[:,:,None])+np.array([182,153,103])*scr[:,:,None]
  img[row*k:(row+1)*k,col*k:(col+1)*k]=v
  smooth[row*k:(row+1)*k,col*k:(col+1)*k]=103+g*1.3-edge*1.7
insert(img,smooth,(0,0))
for i,(base,p) in enumerate([((87,53,34),(1024,0)),((59,36,25),(1536,0)),((192,167,122),(1024,512)),((51,46,39),(1536,512))]):
 g=grain(512);y,x=np.mgrid[0:512,0:512];img=np.zeros((512,512,3));img[:]=base;img+=g[:,:,None]*np.array([1.2,.95,.7])
 # subtle fine surface scratches, aged thumb-rub in one corner
 mask=Image.new('L',(512,512));d=ImageDraw.Draw(mask)
 for j in range(15):
  x0,y0=map(int,rng.integers(8,488,2));length=int(rng.integers(8,24));d.line((x0,y0,x0+length,y0+int(rng.integers(-2,3))),fill=int(rng.integers(10,38)),width=1)
 mask=np.asarray(mask.filter(ImageFilter.GaussianBlur(.35)))/255
 img=img*(1-mask[:,:,None])+np.array([170,133,91])*mask[:,:,None]
 insert(img,110+g*.6-mask*45,p)
A.save(out/'BoardVeneer.png');S.save(out/'BoardSurface.png')

"""Generate original albedo and packed metallic/smoothness map (R/A)."""
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(1974)
y,x=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3),np.uint8);B=np.zeros((N*2,N*2,4),np.uint8)
def noise(sx,sy):
 im=Image.fromarray(np.uint8(rng.random((sy,sx))*255))
 return np.array(im.resize((N,N),Image.Resampling.BICUBIC))/255-.5
for index,base in enumerate([(121,84,55),(69,49,39),(145,107,73),(120,105,73)]):
 if index<3:
  w=y+.013*np.sin(x*6.28*1.1+.6)+.022*noise(7,12)+.02*np.sin(2*np.pi*x*1.5+index)*np.sin(y*10)+.026*noise(5,70)
  periodic=np.sin(2*np.pi*w*48+.9*noise(9,65))+.35*np.sin(2*np.pi*w*124)
  streak=noise(16,190);fine=noise(50,350)
  tone=5.2*periodic+22*streak+8*fine+21*noise(9,9)+7*noise(40,40)
  # small pores, faint pits, polish wear. Veneer edge rub controlled by UV.
  tone-=np.maximum(0,(noise(75,370)-.18))*22
  edge=np.exp(-np.minimum(y,1-y)*42)+.6*np.exp(-np.minimum(x,1-x)*34)
  edge*=.65+.55*noise(22,16);tone+=6*edge
  if index==2:
   # faint discoloration where the family kept things on the top; never a decal
   tone+=13*np.exp(-((x-.26)/.22)**2-((y-.66)/.34)**2)
   tone-=12*np.exp(-((x-.78)/.18)**2-((y-.18)/.21)**2)
   r=np.sqrt(((x-.74)/.085)**2+((y-.61)/.135)**2)
   tone-=4*np.exp(-((r-1)/.10)**2)*(1+noise(17,17))
  if index==1:
   tone-=5*np.exp(-((x-.55)/.30)**2-((y-.3)/.25)**2)
  rgb=np.clip(np.array(base)[None,None,:]+tone[:,:,None]*np.array([1.0,.78,.58]),0,255)
  smooth=np.uint8(np.clip(113+22*noise(14,32)+20*edge-13*noise(50,120),45,160))
  metal=np.zeros((N,N),np.uint8)
 else:
  stain=18*noise(32,32)+8*noise(120,120)+17*noise(8,8)
  rgb=np.clip(np.array(base)[None,None,:]+stain[:,:,None]*np.array([1.0,1.05,.75]),0,255)
  smooth=np.uint8(np.clip(143+55*noise(45,45),70,180));metal=np.full((N,N),185,np.uint8)
 tile=Image.fromarray(np.uint8(rgb)); wear=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(wear,'RGBA')
 for k in range(55 if index<3 else 15):
  xx=int(rng.uniform(8,504));yy=int(rng.uniform(8,504));ln=int(rng.uniform(5,35 if index<3 else 12));d.line((xx,yy,min(511,xx+ln),yy+int(rng.uniform(-2,3))),fill=(166,120,75,int(rng.uniform(15,45))),width=1)
 tile=Image.alpha_composite(tile.convert('RGBA'),wear).convert('RGB')
 # Pillow top-down tile indices; UV v bottom-up conversion handled in mesh generator.
 ox=(index%2)*N;oy=(index//2)*N
 A[oy:oy+N,ox:ox+N]=np.asarray(tile)
 B[oy:oy+N,ox:ox+N,0]=metal
 B[oy:oy+N,ox:ox+N,1:3]=0;B[oy:oy+N,ox:ox+N,3]=smooth
Image.fromarray(A).save(out/'WalnutAlbedo.png')
Image.fromarray(B).save(out/'WalnutSurface.png')

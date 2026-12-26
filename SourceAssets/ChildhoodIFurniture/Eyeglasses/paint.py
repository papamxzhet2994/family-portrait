"""Original aged warm tortoiseshell acetate, dark temple tips and muted metal hardware."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/Eyeglasses');rng=np.random.default_rng(7633)
N=512;y,x=np.mgrid[0:N,0:N];u=x/N;v=y/N;A=Image.new('RGB',(1024,1024));S=Image.new('RGBA',(1024,1024))
for i,base in enumerate([(102,57,38),(53,48,42),(136,104,57),(80,57,41)]):
 c=np.asarray(Image.fromarray(np.uint8(rng.random((14,14))*255)).resize((N,N),Image.Resampling.BICUBIC))/255
 shade=(c-.5)*8+rng.normal(0,.65,(N,N));pic=np.zeros((N,N,3));pic[:]=base;pic+=shade[:,:,None]
 if i==0:
  # Patchy translucent-looking rich amber/brown acetate marbling, not an opaque
  # all-black frame nor a loud leopard pattern.
  noise=np.asarray(Image.fromarray(np.uint8(rng.random((12,8))*255)).resize((N,N),Image.Resampling.BICUBIC))/255
  patch=np.clip((noise-.42)*2.1,0,1)*.52;pic=pic*(1-patch[:,:,None])+np.array([174,109,66])*patch[:,:,None]
  dark=np.clip((.36-c)*2.3,0,1)*.42;pic=pic*(1-dark[:,:,None])+np.array([48,31,25])*dark[:,:,None]
 if i==1:
  # Fine molded satin grain and slight wear at rubbed temple ends.
  rub=np.exp(-((y-55)**2)/2200)*(.38+.62*c);pic=pic*(1-rub[:,:,None]*.17)+np.array([91,72,48])*rub[:,:,None]*.17
 mask=Image.new('L',(N,N));d=ImageDraw.Draw(mask)
 for j in range(10):
  cx,cy=map(int,rng.integers(10,480,2));ln=int(rng.integers(8,27));d.line((cx,cy,cx+ln,cy+int(rng.integers(-2,3))),fill=int(rng.integers(14,47)),width=1)
 sc=np.asarray(mask.filter(ImageFilter.GaussianBlur(.35)))/255;pic=pic*(1-sc[:,:,None])+np.array([162,125,83])*sc[:,:,None]
 smooth=np.clip((140 if i==0 else 95 if i==1 else 133 if i==2 else 115)+shade*1.6-sc*30,40,180)
 pack=np.zeros((N,N,4),dtype=np.uint8);pack[:,:,0]=160 if i==2 else 0;pack[:,:,3]=np.uint8(smooth)
 loc=((i%2)*N,(1-i//2)*N);A.paste(Image.fromarray(np.uint8(np.clip(pic,0,255))),loc);S.paste(Image.fromarray(pack),loc)
A.save(out/'Acetate.png');S.save(out/'AcetateSurface.png')

"""Original aged turquoise ceramic glaze and muted botanical petal atlas."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/FlowerJar');rng=np.random.default_rng(411281)
N=256;y,x=np.mgrid[0:N,0:N];u=x/N;v=y/N
A=Image.new('RGB',(1024,512));S=Image.new('RGBA',(1024,512))
cols=[(77,115,113),(52,82,80),(91,128,124),(79,102,62),(157,81,69),(194,146,69),(139,167,157),(124,95,48)]
for i,base in enumerate(cols):
 c=np.asarray(Image.fromarray(np.uint8(rng.random((14,14))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
 shade=c*(8 if i<3 else 11)+rng.normal(0,.8,(N,N));pic=np.zeros((N,N,3));pic[:]=base;pic+=shade[:,:,None]
 if i<3:
  # Kiln glaze color variation, faint vertical throwing lines and tiny surface marks.
  g=2.3*np.sin(v*2*np.pi*15+.3*np.sin(u*19))+1.2*np.sin(v*2*np.pi*37+np.sin(u*11)*.4)
  pic+=g[:,:,None]
  if i==1:
   d=(1-v)**1.4;pic=pic*(1-d[:,:,None]*.32)+np.array([41,56,48])*d[:,:,None]*.32
  if i==0:
   d=np.exp(-((y-234)**2)/1100)*(.2+.7*(c+.5));pic=pic*(1-d[:,:,None]*.17)+np.array([66,66,47])*d[:,:,None]*.17
  mask=Image.new('L',(N,N));dr=ImageDraw.Draw(mask)
  for n in range(10):
   cx,cy=map(int,rng.integers(10,N-12,2));ln=int(rng.integers(4,17));dr.line((cx,cy,cx+ln,cy+int(rng.integers(-2,3))),fill=int(rng.integers(14,32)),width=1)
  sc=np.asarray(mask.filter(ImageFilter.GaussianBlur(.35)))/255;pic=pic*(1-sc[:,:,None])+np.array([129,131,102])*sc[:,:,None]
  smooth=np.clip(134+shade*1.1-sc*25,70,165)
 elif i==3:
  # Long fibers, subtle leaf vein and desaturated dried edges.
  lane=np.exp(-((u-.5)/.027)**2)*7
  veins=np.sin((u-.5)*17+v*22)*np.exp(-abs(u-.5)*3)*1.6
  pic+=(lane+veins)[:,:,None]
  smooth=np.clip(72+shade,35,100)
 elif i in (4,5,6):
  # Darker base, pale thin higher petal edge and faint longitudinal veins.
  grad=(v-.5)*18;fiber=np.sin(u*2*np.pi*9+.45*np.sin(v*11))*1.8
  pic+=(grad+fiber)[:,:,None]*np.array([1.0,.8,.68]);smooth=np.clip(60+shade,30,95)
 else:
  # finely speckled central pollen disc, not thousands of physical seed meshes.
  p=rng.random((N,N));pic+=np.where(p>.90,16,np.where(p<.08,-11,0))[:,:,None];smooth=np.clip(57+shade,30,90)
 loc=((i%4)*N,(1-i//4)*N);A.paste(Image.fromarray(np.uint8(np.clip(pic,0,255))),loc)
 pack=np.zeros((N,N,4),dtype=np.uint8);pack[:,:,3]=np.uint8(smooth);S.paste(Image.fromarray(pack),loc)
A.save(out/'FlowerGlaze.png');S.save(out/'FlowerSurface.png')

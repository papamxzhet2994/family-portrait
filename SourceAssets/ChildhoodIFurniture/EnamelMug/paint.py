"""Seeded original cream enamel, ink-blue rolled rim and tiny exposed steel chips."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/EnamelMug');rng=np.random.default_rng(7633)
N=512;y,x=np.mgrid[0:N,0:N];u=x/N;v=y/N
A=Image.new('RGB',(1024,1024));S=Image.new('RGBA',(1024,1024))
for i,base in enumerate([(202,192,161),(178,168,143),(57,70,72),(197,187,154)]):
 # Glaze color has a small warm/cool variation and very restrained ceramic mottling.
 coarse=np.asarray(Image.fromarray(np.uint8(rng.random((16,16))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
 shade=coarse*4+rng.normal(0,.65,(N,N));pic=np.zeros((N,N,3),float);pic[:]=base;pic+=shade[:,:,None]
 if i==0:
  # Lower wall grime and a faint age line, not rust covering the whole cup.
  pic-=((v)**3*4.5+np.exp(-((y-470)**2)/2200)*3)[:,:,None]
 if i==1:
  # tea-related staining confined to the inside base; remains recognizably clean cream enamel.
  depth=(1-v)**.87; s=np.exp(-((y-12)**2)/4200)*(.45+.55*(coarse+.5));ring=np.exp(-((y-(257+7*np.sin(u*19)+3*np.sin(u*43)))**2)/170)*(.20+.64*(coarse+.5))+np.exp(-((y-(118+4*np.sin(u*19)))**2)/250)*(.18+.40*(coarse+.5));pic=pic*(1-depth[:,:,None]*.83)+np.array([95,82,63])*depth[:,:,None]*.83;pic=pic*(1-s[:,:,None]*.12-ring[:,:,None]*.16)+np.array([91,70,43])*(s[:,:,None]*.12+ring[:,:,None]*.16)
 mask=Image.new('L',(N,N));d=ImageDraw.Draw(mask)
 # Actual underlying metal revealed only by small irregular chips.
 chips={0:[(86,472,9,5),(354,478,13,7),(225,24,9,5),(437,41,5,4),(124,184,3,3)],
        1:[(75,21,6,3),(392,18,4,3)],
        2:[(94,205,17,14),(255,315,11,9),(432,145,9,7)],
        3:[(154,88,8,4),(382,413,7,3)]}[i]
 for cx,cy,rx,ry in chips:
  pts=[]
  for j in range(10):
   a=2*np.pi*j/10;r=rng.uniform(.65,1.15);pts.append((cx+rx*r*np.cos(a),cy+ry*r*np.sin(a)))
  d.polygon(pts,fill=255)
 blurred=np.asarray(mask.filter(ImageFilter.GaussianBlur(1.0)))/255
 core=np.asarray(mask.filter(ImageFilter.GaussianBlur(.35)))/255
 # Dark oxidized edge around small steel center. Preserve the glossy glaze elsewhere.
 oxid=np.clip(blurred-core*.40,0,1)*.86
 pic=pic*(1-oxid[:,:,None])+np.array([81,64,43])*oxid[:,:,None]
 pic=pic*(1-core[:,:,None]*.92)+np.array([96,101,98])*core[:,:,None]*.92
 # Fine occasional scratch through only the glaze, no exaggerated grime.
 scratches=Image.new('L',(N,N));ds=ImageDraw.Draw(scratches)
 for j in range(9 if i!=2 else 4):
  cx,cy=map(int,rng.integers(30,482,2));ln=int(rng.integers(6,23))
  ds.line((cx,cy,cx+ln,cy+int(rng.integers(-2,3))),fill=int(rng.integers(14,32)),width=1)
 sc=np.asarray(scratches.filter(ImageFilter.GaussianBlur(.4)))/255
 pic=pic*(1-sc[:,:,None])+np.array([129,117,99])*sc[:,:,None]
 roughness=np.clip(166+shade*1.6-oxid*43-core*25-sc*30,40,180)
 metal=np.uint8(np.clip(core*218,0,255));pack=np.zeros((N,N,4),dtype=np.uint8);pack[:,:,0]=metal;pack[:,:,3]=np.uint8(roughness)
 loc=((i%2)*N,(1-i//2)*N);A.paste(Image.fromarray(np.uint8(np.clip(pic,0,255))),loc);S.paste(Image.fromarray(pack),loc)
A.save(out/'EnamelColor.png');S.save(out/'EnamelSurface.png')

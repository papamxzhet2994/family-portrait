"""Original understated generic school subject labels; no copied actual textbook artwork."""
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[1]);r=np.random.default_rng(998746);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
titles=['ГЕОГРАФИЯ','РУССКИЙ ЯЗЫК','ЧТЕНИЕ','ИСТОРИЯ','МАТЕМАТИКА']
colors=[[87,111,125],[82,61,51],[157,135,97],[104,121,88],[74,104,121]]
serif='/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'
sans='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(12,14));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(25,2));streak/=streak.std()
 coarse=gaussian_filter(r.normal(size=(N,N)),(6,7));coarse/=coarse.std()
 edge=np.exp(-np.minimum.reduce([x,y,N-x,N-y])/19)
 if i<5:
  weave=(np.sin(x*2.25)+np.sin(y*2.15))*1.6
  c=np.array(colors[i])+(cloud*3+grain*1.4+streak*1.4+weave+edge*(8+coarse*2))[...,None]
  headwear=np.exp(-np.minimum(y,N-y)/28)*(6+coarse*2.6)
  c+=headwear[...,None]
  smooth=42+grain*4
 else:
  # page edges: many individual leaf separations across thickness X, subdued irregular paper age.
  fine=np.sin(x*1.55+np.sin(y*.014)*.7)*2.5
  bands=np.maximum(0,np.cos(x*.31+np.sin(y*.014)*.38+streak*.12))**8
  c=np.array([178,160,122])+(cloud*2.5+grain*1.1+fine-bands*(16+coarse*2)-edge*8)[...,None]
  smooth=32+grain*3
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 if i<5:
  ink=(181,164,117) if i!=2 else (86,73,53)
  spine_width=172
  # Individual binding decorations: same legacy color family, but not a uniform repeated spine print.
  if i in (0,4):
   for yy0 in (35,N-35):d.line((15,yy0,spine_width-12,yy0),fill=ink,width=2)
  elif i==1:
   for yy0 in (35,46,N-46,N-35):d.line((17,yy0,spine_width-14,yy0),fill=ink,width=1)
  elif i==3:
   d.line((23,76,spine_width-20,76),fill=ink,width=2);d.line((23,N-76,spine_width-20,N-76),fill=ink,width=2)
  title=titles[i]
  if i==2:
   # shorter title on a worn horizontal spine label instead of another rotated spine
   d.rectangle((19,93,spine_width-14,210),outline=ink,width=1)
   d.text((spine_width//2,134),title,font=ImageFont.truetype(serif,25),anchor='mm',fill=ink)
   d.text((spine_width//2,168),'УЧЕБНИК',font=ImageFont.truetype(sans,17),anchor='mm',fill=ink)
  else:
   font=ImageFont.truetype(serif,34 if len(title)<11 else 27)
   label=Image.new('RGBA',(440,76));ld=ImageDraw.Draw(label)
   ld.text((220,38),title,font=font,anchor='mm',fill=(*ink,225))
   label=label.rotate(90,expand=True)
   tile.paste(label,(45,(N-label.height)//2),label)
   d=ImageDraw.Draw(tile)
  # generic cover lettering on distinct broad cloth region. No copied publisher or cover artwork.
  f=ImageFont.truetype(serif,27 if len(title)<11 else 20)
  d.rectangle((213,49,478,461),outline=ink,width=1)
  d.line((239,104,451,104),fill=ink,width=2)
  d.text((345,139),title,font=f,anchor='mm',fill=ink)
  d.text((345,167),'УЧЕБНИК',font=ImageFont.truetype(sans,17),anchor='mm',fill=ink)
  d.line((249,196,441,196),fill=ink,width=1)
  # rubbed cloth edge scuffs and faint printed spine wear
  for k in range(28):
   px,py=r.integers(25,N-34,2);length=int(r.integers(2,12))
   col=tuple(int(v) for v in np.clip(c[py,px]+r.choice([-10,14]),0,255))
   d.line((int(px),int(py),int(px+length),int(py+r.integers(-2,3))),fill=col,width=1)
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=np.asarray(tile)
 S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'SchoolbooksAlbedo.png')
Image.fromarray(S).save(out/'SchoolbooksSurface.png')

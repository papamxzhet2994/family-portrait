"""Original 3×2 radio atlas: mottled amber Bakelite, charcoal, nickel, green printed analog dial, red pointer."""
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np,sys
from pathlib import Path
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41309);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(153,101,49),(39,34,29),(106,110,101),(44,75,63),(135,25,19),(30,28,25)]):
 if t==0:
  w=Y+noise(4,8)*.16+noise(11,31)*.045
  pattern=np.interp((w%1).ravel(),np.linspace(0,1,180),rng.normal(0,1,180)).reshape(N,N)
  tone=14*noise(12,9)+7*noise(35,47)+5*noise(150,160)+pattern*2.7
  tone+=7*np.exp(-np.minimum(Y,1-Y)*45)+4*np.exp(-np.minimum(X,1-X)*45)
  smooth=105+25*noise(25,31)
 elif t==1:
  tone=9*noise(20,25)+4*noise(116,115)+8*noise(6,7)
  smooth=95+20*noise(21,27)
 elif t==2:
  tone=14*noise(6,140)+7*noise(70,170)+9*noise(10,9)
  smooth=148+28*noise(21,35)
 elif t==3:
  tone=5*noise(15,27)+3*noise(90,80)
  smooth=106+15*noise(21,27)
 else:
  tone=5*noise(22,20);smooth=96+10*noise(30,40)
 rgb=np.uint8(np.clip(np.array(b)+tone[:,:,None]*[1,.8,.65],0,255));im=Image.fromarray(rgb)
 d=ImageDraw.Draw(im)
 if t in [0,1,2]:
  # Sparse handling wear, never uniform sprayed chips.
  marks=Image.new('RGBA',(N,N));q=ImageDraw.Draw(marks,'RGBA')
  for i in range(100 if t==0 else 45):
   x=int(rng.uniform(15,494));y=int(rng.uniform(14,490));length=int(rng.uniform(3,27));off=int(rng.uniform(-2,3))
   q.line((x,y,min(505,x+length),y+off),fill=(191,151,108,int(rng.uniform(13,40))),width=1)
  im=Image.alpha_composite(im.convert('RGBA'),marks).convert('RGB')
 if t==3:
  # Exact legible analog scale and original Soviet-era inspired fictional brand.
  d=ImageDraw.Draw(im);font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
  f=ImageFont.truetype(font,24);fb=ImageFont.truetype(bold,36);small=ImageFont.truetype(font,20)
  ink=(218,205,158);d.rounded_rectangle((38,39,474,473),radius=22,outline=(101,133,109),width=5)
  d.text((70,74),'РИТМ',font=fb,fill=ink)
  for yy,tag,labels in [(179,'ДВ',['150','200','250','300']), (338,'СВ',['55','70','100','160'])]:
   d.text((65,yy-44),tag,font=f,fill=ink)
   d.line((66,yy,448,yy),fill=ink,width=3)
   for i in range(25):
    x=66+(382*i)//24;d.line((x,yy,x,yy+(25 if i%8==0 else 13)),fill=ink,width=3 if i%8==0 else 2)
   for i,l in enumerate(labels):
    d.text((max(47,min(411,61+i*125)),yy+31),l,font=small,fill=ink)
   d.line((67,274 if yy==179 else 430,449,274 if yy==179 else 430),fill=(69,101,80),width=3)
 ox=t%3*N;oy=t//3*N;A[oy:oy+N,ox:ox+N]=np.asarray(im)
 S[oy:oy+N,ox:ox+N,0]=195 if t==2 else 0
 S[oy:oy+N,ox:ox+N,3]=np.uint8(np.clip(smooth,50,195))
Image.fromarray(A).save(out/'RadioAlbedo.png')
Image.fromarray(S).save(out/'RadioSurface.png')

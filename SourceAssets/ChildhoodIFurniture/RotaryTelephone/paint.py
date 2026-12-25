"""Original 3×2 telephone atlas: oxblood Bakelite, rubber, amber dial, numerals, directory card, nickel."""
from PIL import Image,ImageDraw,ImageFont
import numpy as np,sys,math
from pathlib import Path
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41308);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(124,45,34),(42,38,33),(178,142,79),(81,62,41),(218,199,153),(120,125,118)]):
 if t==0:
  w=Y+noise(4,8)*.16+noise(11,31)*.045
  pattern=np.interp((w%1).ravel(),np.linspace(0,1,180),rng.normal(0,1,180)).reshape(N,N)
  tone=14*noise(12,9)+7*noise(35,47)+5*noise(150,160)+pattern*2.7
  tone+=7*np.exp(-np.minimum(Y,1-Y)*45)+4*np.exp(-np.minimum(X,1-X)*45);smooth=125+25*noise(25,31)
 elif t==1:
  tone=9*noise(20,25)+4*noise(116,115)+8*noise(6,7);smooth=75+18*noise(21,27)
 elif t==2:
  tone=13*noise(12,14)+5*noise(85,65)+8*noise(5,9);smooth=142+23*noise(21,35)
 elif t==3:
  tone=6*noise(14,22)+3*noise(75,90);smooth=74+12*noise(21,27)
 elif t==4:
  tone=7*noise(11,21)+5*noise(75,90)+12*noise(5,7);smooth=83+10*noise(22,25)
 else:
  tone=14*noise(6,140)+7*noise(70,170)+9*noise(10,9);smooth=148+28*noise(21,35)
 rgb=np.uint8(np.clip(np.array(b)+tone[:,:,None]*[1,.76,.62],0,255));im=Image.fromarray(rgb)
 if t in [0,1,2,5]:
  marks=Image.new('RGBA',(N,N));q=ImageDraw.Draw(marks,'RGBA')
  for i in range(75 if t==0 else 35):
   x=int(rng.uniform(15,494));y=int(rng.uniform(14,490));length=int(rng.uniform(3,27));off=int(rng.uniform(-2,3))
   q.line((x,y,min(505,x+length),y+off),fill=(191,151,108,int(rng.uniform(13,40))),width=1)
  im=Image.alpha_composite(im.convert('RGBA'),marks).convert('RGB')
 if t in [3,4]:
  d=ImageDraw.Draw(im);font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
  ink=(224,211,172)
  if t==3:
   # Face UV rotates 180 degrees to read from +Y; printed numerals centered on physical holes.
   f=ImageFont.truetype(bold,67)
   d.ellipse((26,26,486,486),outline=(93,71,42),width=5)
   radius=.0515/.069*247
   for i in range(10):
    a=math.tau*i/10;x=256-radius*math.cos(a);y=256+radius*math.sin(a)
    label=str((i+1)%10)
    d.text((x,y),label,font=f,anchor='mm',fill=ink)
  else:
   dark=(76,54,33);f=ImageFont.truetype(font,24);fb=ImageFont.truetype(bold,45)
   d.ellipse((34,34,478,478),outline=(118,92,57),width=7)
   d.ellipse((56,56,456,456),outline=(152,122,75),width=3)
   d.text((256,192),'ТЕЛЕФОН',font=f,anchor='mm',fill=dark)
   d.line((138,229,374,229),fill=(137,112,72),width=4)
   d.text((256,275),'4-28-17',font=fb,anchor='mm',fill=dark)
   d.line((138,311,374,311),fill=(137,112,72),width=4)
 ox=t%3*N;oy=t//3*N;A[oy:oy+N,ox:ox+N]=np.asarray(im)
 S[oy:oy+N,ox:ox+N,0]=195 if t==5 else 0
 S[oy:oy+N,ox:ox+N,3]=np.uint8(np.clip(smooth,50,195))
Image.fromarray(A).save(out/'PhoneAlbedo.png')
Image.fromarray(S).save(out/'PhoneSurface.png')

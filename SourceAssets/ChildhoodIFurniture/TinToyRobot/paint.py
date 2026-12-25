"""Original 4×2 stamped toy atlas: chipped mint enamel, dark brown, dark steel, muted blue, copper, graphite, printed cream gauge, red lens."""
from PIL import Image,ImageDraw,ImageFont
import numpy as np,sys,math
from pathlib import Path
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41317);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*4,3),np.uint8);S=np.zeros((N*2,N*4,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(132,150,108),(69,49,39),(57,70,69),(90,133,145),(132,82,50),(66,64,56),(201,186,141),(156,40,28)]):
 tone=(8*noise(13,17)+5*noise(75,95)+5*noise(5,7)) if t!=7 else (6*noise(12,18)+3*noise(70,80))
 if t in [0,1,2,3]:
  edge=np.exp(-np.minimum(Y,1-Y)*47)+np.exp(-np.minimum(X,1-X)*47)
  tone+=7*edge
  # tiny irregular dark chips along pressed edges, not oversprayed grime
  grain=12*noise(22,22)+5*noise(125,130)
  chip=np.clip((grain-5)/10,0,.7)*np.clip(edge*1.6,0,1)
  rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.72],0,255)
  rgb=rgb*(1-chip[:,:,None])+chip[:,:,None]*np.array([92,87,75])
  smooth=107+23*noise(20,25)
  metal=np.uint8(np.clip(22+chip*160,0,255))
 elif t in [4,5]:
  rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.73]+noise(9,115)[:,:,None]*[7,6,5],0,255)
  smooth=133+27*noise(20,25);metal=np.full((N,N),170 if t==4 else 130,np.uint8)
 else:
  rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.7],0,255);smooth=(156 if t==7 else 84)+13*noise(20,25);metal=np.zeros((N,N),np.uint8)
 im=Image.fromarray(np.uint8(rgb))
 if t in [0,1,2,3,4,5]:
  marks=Image.new('RGBA',(N,N));q=ImageDraw.Draw(marks,'RGBA')
  for i in range(63 if t<4 else 31):
   x=int(rng.uniform(14,493));y=int(rng.uniform(13,490));length=int(rng.uniform(3,24));off=int(rng.uniform(-2,3))
   q.line((x,y,min(505,x+length),y+off),fill=(191,170,135,int(rng.uniform(11,38))),width=1)
  im=Image.alpha_composite(im.convert('RGBA'),marks).convert('RGB')
 if t==6:
  d=ImageDraw.Draw(im);f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',34);small=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',22)
  dark=(62,65,47);d.arc((72,68,440,436),205,335,fill=dark,width=7)
  for i in range(9):
   a=math.radians(205+130*i/8);d.line((256+166*math.cos(a),252+166*math.sin(a),256+148*math.cos(a),252+148*math.sin(a)),fill=dark,width=5)
  d.text((256,302),'К-7',font=f,anchor='mm',fill=dark)
  d.text((256,350),'ЗАВОД',font=small,anchor='mm',fill=dark)
 ox=t%4*N;oy=t//4*N;A[oy:oy+N,ox:ox+N]=np.asarray(im)
 S[oy:oy+N,ox:ox+N,0]=metal
 S[oy:oy+N,ox:ox+N,3]=np.uint8(np.clip(smooth,50,195))
Image.fromarray(A).save(out/'TinAlbedo.png')
Image.fromarray(S).save(out/'TinSurface.png')

"""Original 4×2 atlas: cream enamel, sage-green enamel, black Bakelite, nickel, warm oxidized mouth metal, dark enamel, cream plain spout and blackened base."""
from PIL import Image,ImageDraw,ImageFilter
import numpy as np,sys,math
from pathlib import Path
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41326);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*4,3),np.uint8);S=np.zeros((N*2,N*4,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(207,195,155),(142,162,132),(43,38,33),(133,133,117),(125,83,56),(54,50,42),(207,195,155),(91,78,50)]):
 tone=(8*noise(13,17)+4*noise(75,95)+5*noise(5,7))
 edge=np.exp(-np.minimum(Y,1-Y)*45)+np.exp(-np.minimum(X,1-X)*45)
 if t in [0,1,6]:
  base=np.array(b)+tone[:,:,None]*[1,.9,.72]
  # Rare exposed metal flecks specifically at the folded rims and lower foot.
  grain=14*noise(35,35)+6*noise(120,135)
  e=np.exp(-np.minimum(Y,1-Y)*35)
  chip=np.clip((grain-5.8)/6.7,0,.8)*np.clip(e*1.6,0,1)
  if t==0:base-=np.exp(-((Y-.94)/.08)**2)[:,:,None]*[10,12,16]
  rgb=np.clip(base*(1-chip[:,:,None])+chip[:,:,None]*np.array([107,94,77]),0,255)
  smooth=155+19*noise(20,25)-45*chip
  metal=np.uint8(np.clip(chip*165,0,255))
 elif t in [3,4,7]:
  rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.73]+noise(9,115)[:,:,None]*[8,7,5],0,255)
  if t==7:rgb-=np.exp(-((Y-.9)/.3)**2)[:,:,None]*[13,10,8]
  smooth=(142 if t!=7 else 90)+27*noise(20,25);metal=np.full((N,N),175 if t!=7 else 65,np.uint8)
 else:
  rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.7],0,255);smooth=103+16*noise(20,25);metal=np.zeros((N,N),np.uint8)
 im=Image.fromarray(np.uint8(rgb));marks=Image.new('RGBA',(N,N));q=ImageDraw.Draw(marks,'RGBA')
 for i in range(55 if t in [0,1,6] else 35):
  x=int(rng.uniform(14,493));y=int(rng.uniform(13,490));length=int(rng.uniform(3,22));off=int(rng.uniform(-2,3))
  q.line((x,y,min(505,x+length),y+off),fill=(191,173,133,int(rng.uniform(8,30))),width=1)
 im=Image.alpha_composite(im.convert('RGBA'),marks).convert('RGB')
 if t==0:
  # One understated, faded Soviet-style botanical transfer on the front.
  # Printed into original enamel texture, not an added decal object or clutter.
  flower=Image.new('RGBA',(N,N));d=ImageDraw.Draw(flower,'RGBA')
  olive=(87,111,76,108);leaf=(102,126,82,102);ochre=(172,126,62,107)
  d.line([(239,302),(244,282),(251,258),(260,233),(268,216)],fill=olive,width=3)
  for coords in [[(247,275),(222,267),(218,253),(235,256),(248,270)],[(252,260),(273,253),(284,239),(267,241),(253,255)],[(260,239),(241,231),(238,219),(253,222),(261,236)],[(243,289),(258,284),(271,271),(258,271),(244,284)]]:
   d.polygon(coords,fill=leaf)
  for i in range(5):
   a=math.tau*i/5;cx=269+10*math.cos(a);cy=211+10*math.sin(a);d.ellipse((cx-6,cy-5,cx+6,cy+5),fill=ochre)
  d.ellipse((265,207,273,215),fill=(134,102,57,125))
  im=Image.alpha_composite(im.convert('RGBA'),flower).convert('RGB')
 ox=t%4*N;oy=t//4*N;A[oy:oy+N,ox:ox+N]=np.asarray(im)
 S[oy:oy+N,ox:ox+N,0]=metal
 S[oy:oy+N,ox:ox+N,3]=np.uint8(np.clip(smooth,50,195))
Image.fromarray(A).save(out/'KettleAlbedo.png')
Image.fromarray(S).save(out/'KettleSurface.png')

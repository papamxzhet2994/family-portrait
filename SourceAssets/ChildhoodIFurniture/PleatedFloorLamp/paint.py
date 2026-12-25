"""Original 4×2 atlas: warm woven cloth, tailored hem, frosted liner, aged brass, walnut, oxidized hardware, felt, frosted bulb."""
from PIL import Image,ImageDraw
import numpy as np,sys
from pathlib import Path
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41358);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*4,3),np.uint8);S=np.zeros((N*2,N*4,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(202,179,128),(150,111,63),(219,201,158),(145,110,57),(86,53,35),(89,73,43),(48,41,34),(224,209,165)]):
 if t in [0,1,2]:
  # Distinct warp/weft threads; tiny crossing alternating fibres, mild aged
  # cloth stain from handling at top/bottom but never baked fold shading.
  yy,xx=np.mgrid[0:N,0:N]
  weave=(((xx%4)==0).astype(float)-.35)*2.8+(((yy%3)==0).astype(float)-.4)*2.4
  weave+=(((xx+yy)%5)==0)*1.1
  tone=weave+5*noise(140,90)+6*noise(25,34)+4*noise(6,7)
  if t==0:
   edge=np.exp(-np.minimum(Y,1-Y)*16)
   tone-=8*edge+4*noise(9,8)*edge
   tone-=3*np.exp(-((X-.31)/.03)**2-((Y-.74)/.14)**2)
  if t==1:tone+=4*noise(7,80)
  smooth=55+12*noise(25,33);metal=np.zeros((N,N),np.uint8)
 elif t in [3,5]:
  tone=15*noise(7,95)+8*noise(60,150)+13*noise(8,10)
  tone-=8*np.maximum(0,noise(18,30)-.08)
  smooth=(149 if t==3 else 122)+24*noise(25,37);metal=np.full((N,N),182 if t==3 else 134,np.uint8)
 elif t==4:
  w=Y+noise(4,8)*.055+noise(11,31)*.018
  g=np.interp((w%1).ravel(),np.linspace(0,1,240),rng.normal(0,1,240)).reshape(N,N)
  tone=4*g+11*noise(10,9)+7*noise(25,60)+4*noise(145,160)+9*noise(5,90)
  edge=np.exp(-np.minimum(Y,1-Y)*47)+np.exp(-np.minimum(X,1-X)*47);tone+=6*edge
  smooth=104+23*noise(20,25);metal=np.zeros((N,N),np.uint8)
 else:
  tone=6*noise(12,18)+4*noise(70,80);smooth=(94 if t==7 else 60)+13*noise(20,25);metal=np.zeros((N,N),np.uint8)
 rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.72],0,255);im=Image.fromarray(np.uint8(rgb))
 if t in [3,4,5,6]:
  marks=Image.new('RGBA',(N,N));q=ImageDraw.Draw(marks,'RGBA')
  for i in range(65 if t==4 else 42):
   x=int(rng.uniform(14,493));y=int(rng.uniform(13,490));length=int(rng.uniform(3,28));off=int(rng.uniform(-2,3))
   q.line((x,y,min(505,x+length),y+off),fill=(191,162,100,int(rng.uniform(10,35))),width=1)
  im=Image.alpha_composite(im.convert('RGBA'),marks).convert('RGB')
 ox=t%4*N;oy=t//4*N;A[oy:oy+N,ox:ox+N]=np.asarray(im)
 S[oy:oy+N,ox:ox+N,0]=metal
 S[oy:oy+N,ox:ox+N,3]=np.uint8(np.clip(smooth,40,195))
Image.fromarray(A).save(out/'LampAlbedo.png')
Image.fromarray(S).save(out/'LampSurface.png')

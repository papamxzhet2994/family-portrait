from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/DesktopTower'
rng=np.random.default_rng(200204)
N=256
albedo=np.zeros((N*2,N*4,3),float);normal=np.zeros_like(albedo)
# warm aged ivory steel; dark grey bay; faded grey; dark aperture;
# cream ABS; muted status LED; steel screw; rubber feet
for cell,color in enumerate([(191,188,177),(66,65,58),(112,110,101),(35,40,40),(201,195,178),(76,112,101),(132,132,126),(45,45,43)]):
 broad=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 noise=rng.normal(0,1,(N,N));fleck=(rng.random((N,N))<.006)
 y,x=np.indices((N,N));edge=(np.maximum(abs(x-N/2),abs(y-N/2))/(N/2))**8
 h=.15*noise+.35*broad+.35*fleck
 light=9*broad+1.5*noise+3*fleck-5*edge
 if cell in [0,4]:
  light+=.8*np.sin(x*.17)+.7*np.sin(y*.34)
  # sparse thin scuffs, subtle dirt near edges
  scratch=Image.new('L',(N,N));d=ImageDraw.Draw(scratch)
  for _ in range(17):
   xx=int(rng.integers(0,N));yy=int(rng.integers(0,N));length=int(rng.integers(4,23))
   d.line([(xx,yy),(xx+length,yy+int(rng.integers(-2,3)))],fill=int(rng.integers(20,65)),width=1)
  sc=np.array(scratch).astype(float)/255
  light+=sc*13;h-=sc*.55
 if cell==5:light=4*broad+.5*noise;h=.02*noise
 dy,dx=np.gradient(h);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//4)*N;col=cell%4*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(root/'TowerShell.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(root/'TowerNormal.png')

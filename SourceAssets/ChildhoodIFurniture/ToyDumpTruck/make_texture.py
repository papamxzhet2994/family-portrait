from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/ToyDumpTruck'
rng=np.random.default_rng(197502)
N=256
albedo=np.zeros((N*2,N*4,3),float);normal=np.zeros_like(albedo)
# Mustard enamel, blackened chassis, worn metal, rubber, smoked teal glass,
# oxide orange hub, age-yellowed lens, blue bed enamel.
for cell,color in enumerate([(180,130,62),(61,56,48),(117,110,93),(49,47,44),(76,111,113),(138,83,53),(181,170,130),(75,111,127)]):
 broad=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
 noise=rng.normal(0,1,(N,N));y,x=np.indices((N,N));edge=(np.maximum(abs(x-N/2),abs(y-N/2))/(N/2))**8
 h=.23*noise+.45*broad
 light=18*broad+2.2*noise-5*edge
 if cell in [0,7,5]:
  wear=Image.new('L',(N,N));d=ImageDraw.Draw(wear)
  for _ in range(28):
   xx=int(rng.integers(0,N));yy=int(rng.integers(0,N));length=int(rng.integers(2,18))
   d.line([(xx,yy),(xx+length,yy+int(rng.integers(-2,3)))],fill=int(rng.integers(30,125)),width=1)
  sc=np.array(wear).astype(float)/255
  tint=np.stack((-sc*25,-sc*20,-sc*15),axis=2);h-=sc*.9
 else:tint=0
 if cell==4:light=6*broad+.5*noise;h=.02*noise
 if cell==3:light=11*broad+2*noise
 dy,dx=np.gradient(h);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(h)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
 row=(1-cell//4)*N;col=cell%4*N
 albedo[row:row+N,col:col+N]=np.asarray(color)+light[...,None]+tint
 normal[row:row+N,col:col+N]=(nor*.5+.5)*255
Image.fromarray(np.uint8(np.clip(albedo,0,255))).save(root/'TruckShell.png')
Image.fromarray(np.uint8(np.clip(normal,0,255))).save(root/'TruckNormal.png')

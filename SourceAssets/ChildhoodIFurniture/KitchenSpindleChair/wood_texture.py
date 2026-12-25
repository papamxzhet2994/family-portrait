"""Build directional aged lacquered hardwood atlas. Original procedural artwork."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
O=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/KitchenSpindleChair'; O.mkdir(parents=True,exist_ok=True)
n=512;rng=np.random.default_rng(20261224);x,y=np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,n))
def noise(w,h):
 a=Image.fromarray(np.uint8(rng.random((h,w))*255));return np.asarray(a.resize((n,n),Image.Resampling.BICUBIC)).astype(float)/255-.5
col=np.zeros((1024,1024,3),np.uint8);normal=col.copy()
for i,base in enumerate([(153,111,72),(111,75,47),(65,46,33),(124,90,56)]):
 warp=x+.014*np.sin(y*12+x*6)+.012*noise(17,5)
 # Interrupted open grain, subtle stripped varnish, irregular long scratches and pale worn spots.
 lines=np.sin(warp*390+noise(24,7)*4);fine=np.sin(warp*1250+noise(120,12)*4)
 knots=noise(12,5);gr=np.maximum(0,lines)**9
 pat=noise(64,9)*18+noise(12,6)*17-8*gr+fine*1.3+knots*8 + noise(95,18)*5
 chips=np.maximum(0,noise(42,38)-.25)*32
 scratches=np.maximum(0,noise(250,20)-.41)*65
 wear=np.maximum(0,noise(15,9)-.22)*60
 c=np.clip(np.array(base)[None,None,:]+(pat+chips+scratches+wear)[:,:,None]*np.array([1.0,.90,.72]),0,255)
 height=lines*.001+fine*.0004-gr*.0012+noise(230,19)*.0004+chips*.00003
 gy,gx=np.gradient(height);b=np.stack((-gx*170,-gy*170,np.ones_like(gx)),axis=2);b/=np.maximum(1e-8,np.linalg.norm(b,axis=2,keepdims=True))
 yy=(1-i//2)*n;xx=(i%2)*n
 col[yy:yy+n,xx:xx+n]=c.astype(np.uint8);normal[yy:yy+n,xx:xx+n]=np.clip((b*.5+.5)*255,0,255).astype(np.uint8)
Image.fromarray(col).save(O/'ChairWood.png');Image.fromarray(normal).save(O/'ChairNormal.png')

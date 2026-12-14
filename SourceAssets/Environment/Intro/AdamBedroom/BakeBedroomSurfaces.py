"""Small CPU-authored texture library for the bedroom. Run with Pillow + NumPy."""
from pathlib import Path
import math,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
n=512
rng=np.random.default_rng(20261214)
y,x=np.mgrid[0:n,0:n]/n
def noise(w,h):
    grid=Image.fromarray(np.uint8(rng.random((h,w))*255))
    return np.asarray(grid.resize((n,n),Image.Resampling.BICUBIC))/255-.5
def col(name,gray,amp=.16):
    arr=np.uint8(np.clip(gray,0,1)*255)
    Image.fromarray(arr).save(out/(name+'.png'),optimize=True)
    gy,gx=np.gradient(gray)
    lengths=np.sqrt((gx*amp*100)**2+(gy*amp*100)**2+1)
    normal=np.stack([.5-.5*gx*amp*100/lengths,.5+.5*gy*amp*100/lengths,.5+.5/lengths],axis=2)
    Image.fromarray(np.uint8(normal*255)).save(out/(name+'Normal.png'),optimize=True)
warp=x+.049*noise(7,4)+.003*np.sin(y*12)
grain=.78+.095*noise(145,6)+.15*noise(49,4)+.094*np.cos(warp*183*math.pi)+.028*noise(256,256)
scr=Image.new('L',(n,n));d=ImageDraw.Draw(scr)
for i in range(68):
    a,b=rng.integers(8,500,2);length=int(rng.integers(2,77))
    d.line([(a,b),(a+int(rng.integers(-2,3)),min(n-5,b+length))],fill=int(rng.integers(25,92)))
col('Veneer',grain-.24*np.asarray(scr.filter(ImageFilter.GaussianBlur(.42)))/255,.065)
col('Enamel',.87+.04*noise(8,8)+.059*noise(58,54)+.08*noise(256,238),.035)
col('Cloth',.76+.08*np.cos(x*math.tau*128)*np.sin(y*math.tau*96)+.109*noise(7,9)+.04*noise(256,256),.052)
col('Plaster',.86+.16*noise(6,7)+.09*noise(28,30)+.11*noise(112,114),.09)
col('Lino',.82+.13*noise(7,8)+.22*noise(85,59)+.12*noise(240,228),.044)
# Draw a worn runner. The double stitched border is in the albedo; twisted pile is in the normal.
rug=Image.new('RGB',(n,n),'#555848');q=ImageDraw.Draw(rug)
q.rounded_rectangle((12,12,499,499),radius=17,fill='#7c503e',outline='#b39c6e',width=3)
q.rounded_rectangle((26,24,485,487),radius=13,fill='#484d48',outline='#9d674e',width=5)
for j in range(5):
    cy=63+j*96
    for cx in (92,256,420):
        q.polygon([(cx,cy-26),(cx+41,cy),(cx,cy+26),(cx-41,cy)],fill='#827758',outline='#a89464',width=2)
        q.polygon([(cx,cy-17),(cx+24,cy),(cx,cy+17),(cx-24,cy)],fill='#614638')
base=np.asarray(rug).astype(float); base*=((.8+.16*noise(89,96)+.19*noise(6,8)+.12*np.cos(x*160*math.pi)*np.cos(y*230*math.pi)))[:,:,None]
Image.fromarray(np.uint8(np.clip(base,0,255))).save(out/'Runner.png',optimize=True)

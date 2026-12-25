"""Generate original worn oak veneer and oxidised brass texture atlas."""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from pathlib import Path
import sys
rng=np.random.default_rng(7633)
N=512
y,x=np.mgrid[0:N,0:N].astype(float)/N
def noise(w,h):
    a=Image.fromarray(np.uint8(rng.random((h,w))*255));return np.asarray(a.resize((N,N),Image.Resampling.BICUBIC))/255-.5
def timber(col,kind):
    drift=.048*np.sin(2*np.pi*(x*.9+.2*y))+.016*np.sin(2*np.pi*(x*3.2+y*.5))+noise(7,8)*.04
    for px,py,amp in [(0.23,.3,.14),(.76,.67,.08)]:
        dx=x-px;dy=y-py;drift+=amp*dy*np.exp(-(dx*dx/(.18**2)+dy*dy/(.12**2)))
    t=y+drift
    grain=np.sin(2*np.pi*t*32+noise(17,30)*1.4)*.35+np.sin(2*np.pi*t*68+noise(12,40)*1.6)*.18
    pore=noise(64,120)*.12+noise(7,96)*.23
    shade=grain*.13+pore*.26+noise(9,8)*.21+noise(22,16)*.05
    arr=np.array(col)[None,None,:]*(1+shade[:,:,None])
    arr=np.clip(arr,0,255).astype('uint8')
    im=Image.fromarray(arr,'RGB');d=ImageDraw.Draw(im,'RGBA')
    for _ in range(75 if kind==0 else 35):
        xx=int(rng.uniform(8,500));yy=int(rng.uniform(8,500));length=int(rng.uniform(2,29))
        d.line((xx,yy,xx+length,yy+int(rng.uniform(-2,3))),fill=(216,187,144,int(rng.integers(10,32))),width=1)
    if kind==0:
        # Faint water glass stain, broken rub marks, never large cartoon blotches.
        over=Image.new('RGBA',(N,N));q=ImageDraw.Draw(over)
        for ang in [(20,146),(178,285),(307,348)]:
            q.arc((322,126,397,200),*ang,fill=(56,39,23,74),width=2)
        q.line((62,366,121,362,157,365),fill=(228,194,145,56),width=2)
        im=Image.alpha_composite(im.convert('RGBA'),over.filter(ImageFilter.GaussianBlur(.35))).convert('RGB')
    return im
atlas=Image.new('RGB',(1024,1024))
atlas.paste(timber((123,88,60),0),(0,0));atlas.paste(timber((122,85,54),1),(512,0));atlas.paste(timber((83,55,36),2),(0,512))
variation=noise(14,32)*.27+noise(90,60)*.08+noise(7,5)*.24
metal=np.clip(np.array([129,114,83])[None,None,:]*(1+variation[:,:,None]),0,255).astype('uint8')
atlas.paste(Image.fromarray(metal),(512,512))
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
atlas.save(out/'DeskVeneer.png')
surface=Image.new('RGBA',(1024,1024))
for box,col in [((0,0,512,512),(0,0,0,94)),((512,0,1024,512),(0,0,0,82)),((0,512,512,1024),(0,0,0,74)),((512,512,1024,1024),(160,0,0,121))]:
    surface.paste(col,box)
surface.save(out/'DeskSurface.png')

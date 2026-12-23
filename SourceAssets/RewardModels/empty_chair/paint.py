"""Generate original stained beech grain + scuff and wood smoothness atlases."""
import random,sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(2160)
# 2x2 square charts. Grain flows along local V. Tubes align long grain to their centerline;
# seat uses front to back; end grain lives in its own chart.
W=512;S=1024
base=np.zeros((S,S,3),dtype='uint8'); surf=np.zeros((S,S,4),dtype='uint8')
x,y=np.meshgrid(np.linspace(0,1,W),np.linspace(0,1,W))
def fnoise(n,m):return np.array(Image.fromarray(rng.integers(0,255,(n,m),dtype='uint8')).resize((W,W),Image.Resampling.BICUBIC))/255-.5
for i in range(4):
    if i<2:
        # Tiny pore variation, winding long growth bands and more prominent broad arched grain.
        xp=x+.012*np.sin(10*y+6*x)+.016*fnoise(5,5)+.028*np.sin(5.1*y+14*x)
        xp+=.020*np.sin(5*y+12*x)
        g=np.sin(90*xp+.5*fnoise(6,23))
        rings=(.5+.5*np.cos(31*xp+2*np.sin(13*y)))**7
        fine=(.5+.5*np.sin(650*xp+6*fnoise(30,41)))**18
        p=fnoise(10,4)*10 + fnoise(90,74)*1.5 + rng.uniform(-1.3,1.3,(W,W))
        shade=3.9*g - 13*rings -9*fine+p + 11*fnoise(5,26) + 10*fnoise(10,18)
        rgb=np.array([109,76,45] if i==0 else [135,95,58],dtype=float)+shade[:,:,None]
        # Worn varnish: brighter ridges with localized rubbed satin patches. Leave plain broad grain.
        rub=np.maximum(fnoise(10,5)*2 + .76*fnoise(7,11)-.34,0)
        rgb+=rub[:,:,None]*np.array([43,36,26]); alpha=136+19*rub-35*fnoise(7,7)-9*rings
    elif i==2:
        radius=np.sqrt((x-.08)**2+(y-.7)**2)*1.2
        g=(.5+.5*np.cos(radius*143+np.sin(8*x)+np.sin(y*17)))**12
        val=3*fnoise(16,16)+10*fnoise(5,5)-15*g+rng.uniform(-2,2,x.shape)
        rgb=np.array([118,89,61])+val[:,:,None];alpha=99+fnoise(5,5)*16
    else:
        # The existing one torn scrap stays on the seat, unlettered dull yellowed paper.
        shade=fnoise(5,5)*16 + fnoise(30,30)*5 + rng.uniform(-1.4,1.4,x.shape)
        rgb=np.array([170,152,119])+shade[:,:,None];alpha=np.full_like(x,59)
    image=Image.fromarray(np.uint8(np.clip(rgb,0,255)));draw=ImageDraw.Draw(image)
    if i in (0,1):
        for j in range(37):
            xp=int(rng.uniform(0,W));yp=int(rng.uniform(0,W))
            length=int(rng.uniform(8,38));dy=int(rng.uniform(-2,3))
            draw.line((xp,yp,xp+dy,yp+length),fill=tuple(np.uint8(np.clip(rgb[yp,xp]+rng.uniform(14,32),0,255))),width=1)
    if i==3:
        # Fold shade on faded paper; no new printed UI or text.
        draw.line((45,426,454,98), fill=(152,137,109),width=2)
    tx=(i%2)*W;ty=(i//2)*W
    base[ty:ty+W,tx:tx+W]=np.asarray(image)
    surf[ty:ty+W,tx:tx+W,3]=np.uint8(np.clip(alpha,0,255))
Image.fromarray(base).save(out/'BeechAlbedo.png',optimize=True)
Image.fromarray(surf,'RGBA').save(out/'BeechSmooth.png',optimize=True)

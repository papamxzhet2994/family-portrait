"""Generate the original Octaver enamel, metal, aged screen and non-emissive lens texture charts."""
from pathlib import Path
import math,random,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True)
rng=random.Random(74189);ng=np.random.default_rng(744189)
W=1024
tiles=[(4,4,1020,508),(4,516,252,764),(260,516,508,764),(516,516,764,764),(772,516,1020,764),(4,772,252,1020),(260,772,508,1020),(516,772,764,1020),(772,772,1020,1020)]
colors=[(42,65,76),(57,88,102),(158,158,148),(32,34,32),(39,43,45),(202,193,169),(157,75,65),(85,133,145),(51,77,85)]
metal=[22,38,195,5,0,4,3,3,20];gloss=[93,107,153,83,60,63,169,174,70]
rgb=Image.new('RGB',(W,W),colors[1]);ms=Image.new('RGBA',(W,W),(42,42,42,78))
fontdir='/usr/share/fonts/truetype/dejavu'
def font(size,bold=True):return ImageFont.truetype(fontdir+'/DejaVuSansCondensed-'+('Bold' if bold else 'Oblique')+'.ttf',size)
for i,(l,t,r,b) in enumerate(tiles):
    w=r-l;h=b-t
    dust=np.array(Image.fromarray(ng.integers(10,55,(max(3,h//35),max(3,w//35)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)*.21-6
    n=ng.normal(0,1.8,(h,w))+dust
    if i==1 or i==8:
        # restrained pebbled powder coat; side bottom shows wear at real contact edges
        cellular=np.array(Image.fromarray(ng.integers(0,55,(max(3,h//10),max(3,w//10)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)
        n+=(cellular-28)*.18
    if i==2:n+=ng.normal(0,2.4,(h,1))
    v=np.clip(np.array(colors[i])[None,None,:]+n[:,:,None],0,255).astype('uint8')
    tile=Image.fromarray(v);mp=Image.fromarray(np.stack([np.full_like(n,metal[i])]*3+[np.clip(gloss[i]-n,0,255)],2).astype('uint8'),'RGBA')
    d=ImageDraw.Draw(tile);m=ImageDraw.Draw(mp)
    if i==0:
        def xy(x,y):return ((x/.544+.5)*w,(.5-y/.357)*h)
        cream=(204,194,163);muted=(176,169,148)
        d.text(xy(0,.146),'ОКТАВЕР',font=font(36),anchor='mm',fill=cream)
        for cx,label in [(-.212,'УРОВЕНЬ'),(.212,'ОКТАВА')]:
            d.text(xy(cx,.037),label,font=font(19),anchor='mm',fill=muted)
            for j in range(9):
                a=math.radians(218-j*29)
                pts=[xy(cx+math.cos(a)*q,.105+math.sin(a)*q) for q in [.051,.056]]
                d.line(pts,fill=muted,width=2)
        for y,lab in [(.063,'I'),(-.004,'II')]:
            d.text(xy(-.165,y),lab,font=font(24),anchor='mm',fill=muted)
        for j in range(530):
            x=rng.randrange(w);y=rng.randrange(h)
            if tile.getpixel((x,y))[0]>155 and rng.random()<.78:d.line((x,y,x+rng.randint(1,3),y),fill=tuple(v[y,x]),width=1)
    if i in (0,1,8):
        for j in range(65 if i==0 else 35):
            edge=rng.randrange(4);p=rng.random()
            x=((.03 if edge==0 else .97 if edge==1 else p)*w)+rng.gauss(0,2.4)
            y=((.03 if edge==2 else .97 if edge==3 else p)*h)+rng.gauss(0,2.0)
            length=rng.randint(2,12);ex=x+(length if edge>1 else rng.gauss(0,2));ey=y+(length if edge<2 else rng.gauss(0,2))
            ww=rng.choice([1,1,2]);d.line((x,y,ex,ey),fill=rng.choice([(106,114,116),(155,150,144),(132,132,126)]),width=ww);m.line((x,y,ex,ey),fill=(191,191,191,135),width=ww)
    if i==4:
        # local pressure polish on rubber tread, not a vinyl texture.
        x,y=np.meshgrid(np.linspace(-.30,.30,w),np.linspace(.23,-.23,h));wear=np.exp(-((x-.043)/.16)**2-((y+.14)/.08)**2)*13
        tile=Image.fromarray(np.uint8(np.clip(v+wear[:,:,None],0,255)));p=np.asarray(mp).copy();p[:,:,3]=np.uint8(np.clip(p[:,:,3]+wear*2.7,0,255));mp=Image.fromarray(p,'RGBA')
    rgb.paste(tile,(l,t));ms.paste(mp,(l,t))
rgb.save(out/'OctaverEnamel.png',optimize=True);ms.save(out/'OctaverSurface.png',optimize=True)

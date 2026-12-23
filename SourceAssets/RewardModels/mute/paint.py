"""Generate original rust-red enamel, brushed cast steel, rubber tread, identification plate and orange lens."""
from pathlib import Path
import math,random,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True)
rng=random.Random(74189);ng=np.random.default_rng(34913)
W=1024
tiles=[(4,4,508,508),(516,4,1020,508),(4,516,252,764),(260,516,508,764),(516,516,764,764),(772,516,1020,574),(4,772,252,1020),(260,772,508,1020),(516,772,764,1020),(772,772,1020,1020)]
colors=[(121,54,34),(92,44,32),(143,142,134),(38,38,38),(46,42,38),(207,189,150),(89,39,34),(169,81,35),(65,47,37),(110,70,43)]
metal=[34,48,207,5,8,7,9,7,166,135];gloss=[88,86,151,64,76,51,62,151,107,99]
rgb=Image.new('RGB',(W,W),colors[1]);ms=Image.new('RGBA',(W,W),(42,42,42,78))
fontdir='/usr/share/fonts/truetype/dejavu'
def font(size,bold=True):return ImageFont.truetype(fontdir+'/DejaVuSansCondensed-'+('Bold' if bold else 'Oblique')+'.ttf',size)
for i,(l,t,r,b) in enumerate(tiles):
    w=r-l;h=b-t
    dust=np.array(Image.fromarray(ng.integers(10,55,(max(3,h//35),max(3,w//35)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)*.21-6
    n=ng.normal(0,1.8,(h,w))+dust
    if i in (0,1,9):
        cell=np.array(Image.fromarray(ng.integers(0,55,(max(3,h//12),max(3,w//12)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)
        n+=(cell-28)*.18
    if i==2:n+=ng.normal(0,2.4,(h,1))
    v=np.clip(np.array(colors[i])[None,None,:]+n[:,:,None],0,255).astype('uint8')
    tile=Image.fromarray(v);mp=Image.fromarray(np.stack([np.full_like(n,metal[i])]*3+[np.clip(gloss[i]-n,0,255)],2).astype('uint8'),'RGBA')
    d=ImageDraw.Draw(tile);m=ImageDraw.Draw(mp)
    if i==5:
        d.rectangle((5,4,w-6,h-5),outline=(121,97,72),width=1)
        d.text((w*.50,h*.49),'МЬЮТ',font=font(30),anchor='mm',fill=(80,56,48))
        for j in range(75):
            x=rng.randrange(w);y=rng.randrange(h)
            if tile.getpixel((x,y))[0]<155 and rng.random()<.70:d.line((x,y,x+rng.randint(1,3),y),fill=tuple(v[y,x]),width=1)
    if i in (0,1,5,9):
        for j in range(90 if i==0 else 35):
            edge=rng.randrange(4);p=rng.random()
            x=((.03 if edge==0 else .97 if edge==1 else p)*w)+rng.gauss(0,2.4)
            y=((.03 if edge==2 else .97 if edge==3 else p)*h)+rng.gauss(0,2)
            length=rng.randint(2,12);ex=x+(length if edge>1 else rng.gauss(0,2));ey=y+(length if edge<2 else rng.gauss(0,2))
            ww=rng.choice([1,1,2]);d.line((x,y,ex,ey),fill=rng.choice([(116,112,112),(150,142,135),(177,165,155)]),width=ww);m.line((x,y,ex,ey),fill=(191,191,191,135),width=ww)
    if i==3 or i==4:
        x,y=np.meshgrid(np.linspace(-.30,.30,w),np.linspace(.23,-.23,h));wear=(np.exp(-((x-.043)/.16)**2-((y+.03)/.08)**2)+.55*np.exp(-((x+.05)/.11)**2-((y-.12)/.07)**2))*13
        tile=Image.fromarray(np.uint8(np.clip(v+wear[:,:,None],0,255)));p=np.asarray(mp).copy();p[:,:,3]=np.uint8(np.clip(p[:,:,3]+wear*2.7,0,255));mp=Image.fromarray(p,'RGBA')
    rgb.paste(tile,(l,t));ms.paste(mp,(l,t))
rgb.save(out/'MuteEnamel.png',optimize=True);ms.save(out/'MuteSurface.png',optimize=True)

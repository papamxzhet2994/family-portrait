"""Generate original muted hammer-enamel, brushed alloy and painted fuzz face texture; no logos."""
from pathlib import Path
import math,random,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True)
rng=random.Random(74189);ng=np.random.default_rng(74189)
W=1024
# Atlas chart definitions, synchronized with build.py
tiles=[(4,4,508,508),(516,4,1020,508),(4,516,252,764),(260,516,508,764),(516,516,764,764),(772,516,1020,764),(4,772,252,1020),(260,772,508,1020),(516,772,764,1020),(772,772,1020,1020)]
colors=[(91,64,96),(136,125,124),(74,45,79),(152,147,138),(38,33,34),(193,181,155),(69,49,64),(43,38,38),(120,72,49),(177,134,91)]
metal=[34,181,43,223,2,3,7,5,184,184];gloss=[89,123,86,157,69,67,84,56,138,121]
rgb=Image.new('RGB',(W,W),colors[2]);ms=Image.new('RGBA',(W,W),(42,42,42,78))
fontdir='/usr/share/fonts/truetype/dejavu'
def font(size,bold=True):return ImageFont.truetype(fontdir+'/DejaVuSansCondensed-'+('Bold' if bold else 'Oblique')+'.ttf',size)
for i,(l,t,r,b) in enumerate(tiles):
    w=r-l;h=b-t
    dust=np.array(Image.fromarray(ng.integers(10,55,(max(3,h//35),max(3,w//35)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)*.21-6
    n=ng.normal(0,1.8,(h,w))+dust
    if i==0 or i==2:
        # Hammer texture (old kiln-baked enamel) plus broad faded areas; no opaque dirt overlays.
        cellular=np.array(Image.fromarray(ng.integers(0,55,(max(3,h//10),max(3,w//10)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)
        n+=(cellular-28)*.18
    if i in (1,3):n+=ng.normal(0,3.8,(h,1))
    v=np.clip(np.array(colors[i])[None,None,:]+n[:,:,None],0,255).astype('uint8')
    tile=Image.fromarray(v);mp=Image.fromarray(np.stack([np.full_like(n,metal[i])]*3+[np.clip(gloss[i]-n,0,255)],2).astype('uint8'),'RGBA')
    d=ImageDraw.Draw(tile);m=ImageDraw.Draw(mp)
    if i==0:
        def xy(x,y):return ((x/.418+.5)*w,(.5-y/.408)*h)
        cream=(204,189,157);d.text(xy(0,-.017),'ФУЗЗ',font=font(54),anchor='mm',fill=cream)
        # Original prefab's broken line silkscreen is now one intentional clipping waveform.
        for sign in (-1,1):
            p=[]
            for j in range(24):
                x=.106+.075*j/23;y=-.015+.009*math.tanh(5*math.sin(j*.64))
                p.append(xy(x*sign,y))
            d.line(p,fill=(178,164,143),width=2)
        for cx,cy,radius in [(.118,.108,.075),(-.118,.108,.075)]:
            for j in range(8):
                a=math.radians(218-j*35)
                pts=[xy(cx+math.cos(a)*q,cy+math.sin(a)*q) for q in [radius,radius+.009]]
                d.line(pts,fill=cream,width=3)
        for j in range(450):
            x=rng.randrange(w);y=rng.randrange(h)
            if tile.getpixel((x,y))[0]>155 and rng.random()<.78:d.line((x,y,x+rng.randint(1,3),y),fill=tuple(v[y,x]),width=1)
    if i==1:
        # Separate aluminum control plate, under the two heavy knobs.
        def xy(x,y):return ((x/.376+.5)*w,(.5-y/.176)*h)
        for cx,name in [(-.118,'ГРОМКОСТЬ'),(.118,'НАСЫЩЕНИЕ')]:
            d.text(xy(cx,-.074),name,font=font(19),anchor='mm',fill=(80,60,67))
        for j in range(40):
            x=rng.randrange(w);y=rng.randrange(h);length=rng.randint(5,30)
            d.line((x,y,x+length,y+rng.choice([0,0,1])),fill=(157,146,141),width=1)
    if i in (0,2):
        # Sparse chipped corners and edge wear, only where the folded sheet is rubbed.
        for j in range(85 if i==0 else 35):
            edge=rng.randrange(4);p=rng.random()
            x=((.03 if edge==0 else .97 if edge==1 else p)*w)+rng.gauss(0,2.4)
            y=((.03 if edge==2 else .97 if edge==3 else p)*h)+rng.gauss(0,2.0)
            length=rng.randint(2,12);ex=x+(length if edge>1 else rng.gauss(0,2));ey=y+(length if edge<2 else rng.gauss(0,2))
            ww=rng.choice([1,1,2]);d.line((x,y,ex,ey),fill=rng.choice([(116,112,112),(150,142,135),(177,165,155)]),width=ww);m.line((x,y,ex,ey),fill=(191,191,191,135),width=ww)
    rgb.paste(tile,(l,t));ms.paste(mp,(l,t))
rgb.save(out/'FuzzEnamel.png',optimize=True);ms.save(out/'FuzzSurface.png',optimize=True)

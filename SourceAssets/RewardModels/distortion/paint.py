"""Generate original pedal silkscreen, enamel wear and packed Unity metallic/smoothness map. Pillow+NumPy."""
from pathlib import Path
import math, random, sys
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True)
rng=random.Random(1937);ng=np.random.default_rng(1937)
W=1024
# Tile interior pixel rectangles, in top-left pixel coordinates. Mesh knows these boundaries.
tiles=[(4,4,508,764),(516,4,764,252),(772,4,1020,252),(516,260,764,508),(772,260,1020,508),(516,516,764,764),(772,516,1020,764),(4,772,508,1020)]
colors=[(81,89,102),(67,75,87),(131,131,122),(42,41,43),(28,30,32),(207,194,163),(134,57,45),(83,80,74)]
met=[38,46,192,3,7,10,5,157];smooth=[99,97,145,67,65,84,145,105]
rgb=Image.new('RGB',(W,W),colors[1]); ms=Image.new('RGBA',(W,W),(46,46,46,99))
for i,(l,t,r,b) in enumerate(tiles):
    w=r-l;h=b-t
    # Longwave patina with restrained paint grain, not uniformly broadcast scratches.
    n=ng.normal(0,1.9,(h,w))+np.array(Image.fromarray(ng.integers(10,55,(max(3,h//47),max(3,w//47)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)*.20-6.3
    if i==2 or i==7:n+=ng.normal(0,1.8,(h,1))
    v=np.clip(np.array(colors[i])[None,None,:]+n[:,:,None],0,255).astype('uint8')
    tile=Image.fromarray(v);mp=Image.fromarray(np.stack([np.full_like(n,met[i])]*3+[np.clip(smooth[i]-n,0,255)],2).astype('uint8'),'RGBA')
    if i==0:
        d=ImageDraw.Draw(tile);m=ImageDraw.Draw(mp)
        def xy(x,y):return ((x/.48+.5)*w,(.5-y/.684)*h)
        def line(a,b,fill,width):d.line([xy(*a),xy(*b)],fill=fill,width=width)
        cream=(204,194,169);faded=(172,167,151)
        def font(size,bold=False):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-'+('Bold' if bold else 'Oblique')+'.ttf',size)
        for cx,label in [(-.139,'ТЕМБР'),(0,'УРОВЕНЬ'),(.139,'ДРАЙВ')]:
            cy=.214
            for j in range(9):
                a=math.radians(218-j*29)
                line((cx+.061*math.cos(a),cy+.061*math.sin(a)),(cx+.068*math.cos(a),cy+.068*math.sin(a)),faded,2 if j%2 else 3)
            d.text(xy(cx,.292),label,font=font(14,True),anchor='mm',fill=cream,stroke_width=0)
        d.text(xy(0,.098),'ИСКАЖЕНИЕ',font=font(31,True),anchor='mm',fill=cream)
        line((-.20,.097),(-.103,.097),faded,2);line((.103,.097),(.20,.097),faded,2)
        # Sparse pressure wear of old silkscreen, genuine bare-metal breaks near enclosure rim.
        for j in range(700):
            x=rng.randrange(w);y=rng.randrange(h)
            if tile.getpixel((x,y))[0]>155 and rng.random()<.77:d.line((x,y,x+rng.randint(1,4),y),fill=tuple(v[y,x]),width=1)
        for k in range(75):
            side=rng.choice([0,1,2,3]);p=rng.random()
            # inset face width/length is slightly less than housing: place abrasion at its outer edge.
            x=(.04 if side==0 else .96 if side==1 else p)*w
            y=(.025 if side==2 else .97 if side==3 else p)*h
            x+=rng.gauss(0,2.4);y+=rng.gauss(0,2.4)
            length=rng.randrange(2,13);ex=x+(length if side>1 else rng.gauss(0,1));ey=y+(length if side<2 else rng.gauss(0,1))
            wid=rng.choice([1,1,2]);d.line((x,y,ex,ey),fill=(143,143,134),width=wid);m.line((x,y,ex,ey),fill=(174,174,174,127),width=wid)
    if i==0:
        # Two contact patches on rim where the musician's shoe has rubbed through the paint.
        # Avoid an all-over distressed noise filter; left control corner and tread heel take the wear.
        for cx,cy,radius in [(-.212,.302,.015),(.205,-.270,.009),(-.203,-.249,.007)]:
            for j in range(65):
                px,py=xy(cx+rng.gauss(0,radius*.35),cy+rng.gauss(0,radius*.64))
                length=rng.uniform(1,6);d.line((px,py,px+length,py-1),fill=rng.choice([(116,119,119),(136,133,126),(155,150,139)]),width=1)
                m.line((px,py,px+length,py-1),fill=(160,160,160,108),width=1)
    if i==3:
        # The molded tread has a subtly burnished pale patch, primarily under the right ball of the foot.
        xx,yy=np.meshgrid(np.linspace(-.25,.25,w),np.linspace(.35,-.35,h))
        worn=np.exp(-((xx-.075)/.094)**2-((yy+.155)/.125)**2)
        buff=(worn*(7+np.maximum(0,np.sin(yy*1900+xx*310))*2))[:,:,None]
        tile=Image.fromarray(np.uint8(np.clip(v+buff,0,255)))
        ap=np.asarray(mp).copy();ap[:,:,3]=np.uint8(np.clip(ap[:,:,3]+worn*36,0,255));mp=Image.fromarray(ap,'RGBA')
    rgb.paste(tile,(l,t));ms.paste(mp,(l,t))
rgb.save(out/'PedalEnamel.png',optimize=True);ms.save(out/'PedalSurface.png',optimize=True)

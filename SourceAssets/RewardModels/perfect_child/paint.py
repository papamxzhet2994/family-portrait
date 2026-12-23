"""Original aged paper print, worn burgundy weave, and dull brass badge finish."""
import sys,math,random
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True)
rng=random.Random(74189);ng=np.random.default_rng(744189)
W=1024
tiles=[(4,4,632,632),(640,4,1020,380),(640,388,1020,632),(4,640,316,1020),(324,640,636,1020),(644,640,1020,1020)]
colors=[(199,180,139),(117,45,54),(156,116,54),(139,100,47),(65,45,32),(160,144,107)]
metal=[0,0,180,202,166,0];gloss=[43,66,141,127,81,48]
rgb=Image.new('RGB',(W,W),colors[5]);ms=Image.new('RGBA',(W,W),(0,0,0,48))
fontdir='/usr/share/fonts/truetype/dejavu'
def font(size,bold=True,serif=True):
 path=fontdir+('/DejaVuSerif'+('-Bold' if bold else '')+'.ttf' if serif else '/DejaVuSans'+('-Bold' if bold else '')+'.ttf')
 return ImageFont.truetype(path,size)
for i,(l,t,r,b) in enumerate(tiles):
    w=r-l;h=b-t
    X,Y=np.meshgrid(np.linspace(0,1,w),np.linspace(0,1,h))
    dust=np.array(Image.fromarray(ng.integers(10,55,(max(3,h//42),max(3,w//42)),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)*.27-8.5
    n=ng.normal(0,1.9,(h,w))+dust
    if i==0:
        edge=np.minimum.reduce([X,1-X,Y,1-Y]);n-=19*np.exp(-edge*34)+13*np.exp(-((X-.88)**2+(Y-.83)**2)*44)
    elif i==1:
        # Longitudinal warp and weft, muted silk/rayon rather than overbusy stripes.
        u,v=np.meshgrid(np.arange(w),np.arange(h))
        n+=2.9*np.sin(u*math.pi*.55)+2.5*np.sin(v*math.pi*1.1)
        n-=11*np.minimum(1,np.maximum(0,(np.abs(X-.5)-.38)*14))
        colorline=(.018+np.abs(X-.5))
        n+=7*np.exp(-((colorline-.44)*40)**2)
    elif i in (2,3,4):
        patina=np.array(Image.fromarray(ng.integers(0,255,(7,9),dtype='uint8')).resize((w,h),Image.Resampling.BICUBIC)).astype(float)/255
        n+=patina*12-7
    v=np.clip(np.array(colors[i])[None,None,:]+n[:,:,None],0,255).astype('uint8')
    tile=Image.fromarray(v);mp=Image.fromarray(np.stack([np.full_like(n,metal[i])]*3+[np.clip(gloss[i]-n,0,255)],2).astype('uint8'),'RGBA')
    d=ImageDraw.Draw(tile);m=ImageDraw.Draw(mp)
    if i==0:
        ink=(111,72,50);light=(137,112,77)
        # A modest generic certificate, no plot events, institutions, or false signature.
        d.rectangle((19,22,w-20,h-23),outline=ink,width=3)
        d.rectangle((26,29,w-27,h-30),outline=light,width=1)
        d.text((w*.5,h*.115),'ПОХВАЛЬНЫЙ ЛИСТ',font=font(39),fill=ink,anchor='mm')
        d.line((w*.12,h*.162,w*.88,h*.162),fill=light,width=2)
        d.text((w*.5,h*.207),'ЗА СТАРАНИЕ',font=font(24,False),anchor='mm',fill=light)
        for y in [.72,.78,.85]:
            d.line((w*.14,h*y,w*.85,h*y),fill=(160,139,104),width=1)
        for j in range(1200):
            x=rng.randrange(w);y=rng.randrange(h)
            if tile.getpixel((x,y))[0]<167 and rng.random()<.57:
                d.point((x,y),fill=tuple(v[y,x]))
        # Faint scored fold that catches light where the old card has bowed.
        d.line((int(w*.69),int(h*.03),int(w*.68),int(h*.85)),fill=(174,157,122),width=1)
    if i in (2,3):
        for j in range(100):
            x=rng.randrange(w);y=rng.randrange(h);length=rng.randint(1,8)
            col=rng.choice([(106,74,40),(167,131,73),(194,146,69)])
            d.line((x,y,x+length,y+rng.randint(-2,3)),fill=col,width=1)
            m.line((x,y,x+length,y+1),fill=(metal[i],metal[i],metal[i],rng.randrange(85,165)),width=1)
    rgb.paste(tile,(l,t));ms.paste(mp,(l,t))
rgb.save(out/'MeritAlbedo.png',optimize=True);ms.save(out/'MeritSurface.png',optimize=True)

"""Original, deterministic veneer and weathered-varnish atlases; no external texture."""
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
from pathlib import Path
import sys
rng=np.random.default_rng(48596);N=512
y,x=np.mgrid[0:N,0:N].astype(float)/N
def noise(w,h):
    return np.array(Image.fromarray(np.uint8(rng.random((h,w))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
def wood(col,top=False):
    # Natural veneer fibers: nonperiodic bands with long, directional variation.
    # No sinusoidal stripe field; stagger fine pores over broad irregular color streaks.
    xx=x+.012*np.sin(y*4+x*2)+noise(5,5)*.009
    for a,b in [(0.19,.28),(.72,.74)]:
        xx += .009*(x-a)*np.exp(-((x-a)/.10)**2-((y-b)/.22)**2)
    profile=rng.normal(0,1,170)
    fiber=np.interp(np.clip(xx,0,1)*169,np.arange(170),profile)*.013
    shade=fiber+noise(170,8)*.075+noise(75,5)*.055+noise(20,3)*.10+noise(8,7)*.10+noise(48,48)*.018
    if top:
        radius=np.hypot(x-.5,y-.5); worn=np.maximum(0,(radius-.39)/.14)*.10+noise(8,8)*.04
        shade+=worn
    rgb=np.clip(np.array(col)[None,None,:]*(1+shade[:,:,None]),0,255).astype('uint8')
    im=Image.fromarray(rgb);over=Image.new('RGBA',(N,N));q=ImageDraw.Draw(over)
    for k in range(100 if top else 45):
        xx1=int(rng.uniform(8,490));yy1=int(rng.uniform(8,490));dx=int(rng.integers(-7,8));dy=int(rng.integers(8,48))
        q.line((xx1,yy1,xx1+dx,yy1+dy),fill=(228,198,150,int(rng.integers(13,44))),width=1)
    if top:
        # faint, broken cup rings; scratched clearcoat from ordinary family use
        for a,b in [(12,95),(124,258),(280,330)]:
            q.arc((130,285,216,371),a,b,fill=(61,43,29,60),width=2)
        for a,b in [(42,138),(160,256)]:
            q.arc((320,104,385,169),a,b,fill=(68,49,32,49),width=2)
        q.line((255,87,242,141,249,163),fill=(235,204,165,73),width=2)
        q.line((406,239,386,286),fill=(230,199,155,48),width=1)
    return Image.alpha_composite(im.convert('RGBA'),over.filter(ImageFilter.GaussianBlur(.35))).convert('RGB')
atlas=Image.new('RGB',(1024,1024))
atlas.paste(wood((151,116,79),True),(0,0));atlas.paste(wood((106,75,46)),(512,0))
atlas.paste(wood((76,51,33)),(0,512));atlas.paste(wood((121,86,52)),(512,512))
out=Path(sys.argv[1]);out.mkdir(exist_ok=True,parents=True);atlas.save(out/'TableVeneer.png')
surface=Image.new('RGBA',(1024,1024))
for a,b,c in [(0,0,119),(512,0,103),(0,512,84),(512,512,91)]:
    al=np.clip(c+noise(12,13)*27+noise(5,5)*35,0,255).astype('uint8')
    arr=np.zeros((N,N,4),dtype='uint8');arr[:,:,3]=al
    surface.paste(Image.fromarray(arr,'RGBA'),(a,b))
surface.save(out/'TableSurface.png')

"""Paint a deterministic shared material atlas for the handmade memory projector."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import sys
out = Path(sys.argv[1])
out.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(4118)
N=384
bases=[(104,114,97),(45,42,37),(123,100,66),(103,67,39),(190,178,153),(89,38,33),(57,48,42),(49,72,67)]
smooth=[.32,.23,.49,.28,.18,.31,.20,.82]
metal=[.08,.04,.62,.0,.0,.10,.01,.36]
atlas=Image.new("RGB",(N*4,N*2))
packed=Image.new("RGBA",atlas.size)
for k,base in enumerate(bases):
    yy,xx=np.mgrid[0:N,0:N]
    coarse=np.asarray(Image.fromarray(rng.integers(0,255,(23,23),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
    noise=rng.normal(0,2.4,(N,N))+coarse*(22 if k in (0,3,4) else 12)
    if k==3:
        noise+=7*np.sin(xx*.13+np.sin(yy*.025)*1.4)+3*np.sin(xx*.67+yy*.008)
    if k==4:
        noise+=2.5*np.cos(xx*1.6)+2.5*np.cos(yy*1.6)
    if k==2: noise+=2*np.sin(yy*2.7)+2*np.sin(yy*.6)
    if k==7: noise+=10*np.cos((xx-N/2)*.018)+7*np.cos((yy-N/2)*.02)
    edge=np.minimum.reduce([xx,yy,N-1-xx,N-1-yy])
    noise-=np.maximum(0,(22-edge)/22)*(13 if k in (0,3,4,5) else 7)
    rgb=np.clip(np.array(base)[None,None,:]+noise[...,None],0,255).astype(np.uint8)
    tile=Image.fromarray(rgb)
    d=ImageDraw.Draw(tile,'RGBA')
    if k in (0,2,3,5,6):
        for j in range(72 if k==0 else 35):
            x=int(rng.integers(10,N-10));y=int(rng.integers(10,N-10))
            length=int(rng.integers(2,22))
            a=int(rng.integers(20,66))
            col=(32,26,19,a) if j%3 else (225,209,174,a)
            d.line((x,y,x+length,y+int(rng.integers(-2,3))),fill=col,width=1)
    if k==0:
        for i in range(75):
            if i%2: x=int(rng.integers(1,30)); y=int(rng.integers(3,N-3))
            else: x=int(rng.integers(3,N-3)); y=N-int(rng.integers(2,30))
            d.ellipse((x,y,x+int(rng.integers(1,6)),y+int(rng.integers(1,4))),fill=(58,52,43,int(rng.integers(70,170))))
    if k==4:
        d=ImageDraw.Draw(tile,'RGBA')
        for side in (0,N-1):
            d.line((side,0,side,N),fill=(83,65,41,95),width=10)
        for i in range(14):
            x=int(rng.integers(4,N-10)); y=int(rng.integers(6,N-10));r=int(rng.integers(4,21))
            d.ellipse((x,y,x+r,y+r*2),fill=(121,93,61,int(rng.integers(3,14))))
    x,y=(k%4)*N,(k//4)*N
    atlas.paste(tile,(x,y))
    surf=np.zeros((N,N,4),dtype=np.uint8)
    surf[...,0]=np.uint8(metal[k]*255)
    surf[...,1:3]=255
    surf[...,3]=np.clip(smooth[k]*255+noise*1.2,0,255).astype(np.uint8)
    packed.paste(Image.fromarray(surf),(x,y))
atlas.save(out/'ProjectorAlbedo.png')
packed.save(out/'ProjectorSurface.png')

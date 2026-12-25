"""Generate original, directionally painted wood/brass albedo and metallic/smoothness atlas."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(916761)
Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3), np.uint8)
S=np.zeros((N*2,N*2,4), np.uint8)
def noise(sx,sy):
    arr=np.uint8(rng.random((sy,sx))*255)
    return np.asarray(Image.fromarray(arr).resize((N,N), Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(122,82,52), (61,42,30), (189,174,132), (131,110,66)]):
    if t<2:
        # Long fibres (U), not a repeated stripe pattern: wavy grain flows around occasional knots.
        w=Y+noise(5,14)*.045+noise(9,65)*.012
        kx,ky=(.71,.30) if t==0 else (.32,.60)
        dx=(X-kx);dy=(Y-ky)
        r=np.sqrt((dx*.63)**2+(dy*1.35)**2)
        w += .065*np.tanh(dy*55)*np.exp(-(r/.20)**2)
        band=noise(8,160)
        # use sampling from a continuous random 1D grain rather than periodic bands
        grain1=np.interp((w%1).ravel(),np.linspace(0,1,400),rng.normal(0,1,400)).reshape(N,N)
        grain2=np.interp((w%1).ravel(),np.linspace(0,1,95),rng.normal(0,1,95)).reshape(N,N)
        striped=(grain1*.7+grain2*1.0)*2.5
        tone=striped+14*band+8*noise(48,250)+11*noise(8,12)+9*noise(25,32)
        tone+=4*np.tanh(noise(6,25)*4)
        wear=np.exp(-np.minimum(Y,1-Y)*45)+.65*np.exp(-np.minimum(X,1-X)*45)
        tone+=8*wear*(.55+noise(14,32)*.65)
        # Small, non-repeating varnish patches.
        tone += 4*np.exp(-((X-.21)/.25)**2-((Y-.63)/.32)**2)
        tone -= 4*np.exp(-((X-.85)/.23)**2-((Y-.10)/.32)**2)
        if t==0:
            # Faded object shadows. No projected lighting or decals.
            tone += 7*np.exp(-((X-.29)/.22)**2-((Y-.48)/.25)**2)
            tone -= 6*np.exp(-((X-.75)/.18)**2-((Y-.56)/.24)**2)
            r=np.sqrt(((X-.22)/.055)**2+((Y-.70)/.14)**2)
            tone -= 3*np.exp(-((r-1)/.11)**2)*(1+noise(10,30))
        rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.80,.62],0,255)
        rough=np.uint8(np.clip(103+28*noise(14,60)+18*wear-13*noise(50,150),65,156))
        metallic=np.zeros((N,N),np.uint8)
    elif t==2:
        tone=6*noise(9,12)+3*noise(45,70)+2*noise(135,148)
        rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.7],0,255)
        rough=np.uint8(np.clip(114+12*noise(18,19),80,145))
        metallic=np.zeros((N,N),np.uint8)
    else:
        stain=18*noise(35,35)+15*noise(8,9)+7*noise(125,110)
        patina=np.maximum(0,noise(15,38)-.08)
        rgb=np.clip(np.array(b)+stain[:,:,None]*[1.2,1.05,.75]+patina[:,:,None]*[-38,6,-6],0,255)
        rough=np.uint8(np.clip(133+48*noise(33,62),75,175))
        metallic=np.full((N,N),183,np.uint8)
    im=Image.fromarray(np.uint8(rgb)).convert('RGBA')
    if t==2:
        from PIL import ImageFont
        dd=ImageDraw.Draw(im);font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf',43)
        tiny=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf',19)
        for i in range(60):
            a=2*np.pi*i/60;ro=237;ri=214 if i%5==0 else 226
            dd.line((256+ri*np.sin(a),256-ri*np.cos(a),256+ro*np.sin(a),256-ro*np.cos(a)),fill=(74,55,36),width=4 if i%5==0 else 2)
        for i in range(1,13):
            a=2*np.pi*i/12;xx=256+183*np.sin(a);yy=256-183*np.cos(a);txt=str(i)
            dd.text((xx,yy),txt,font=font,fill=(73,53,38),anchor='mm')
        dd.ellipse((26,26,486,486),outline=(139,109,74),width=2)
        dd.text((256,345),'МЕХАНИЧЕСКИЕ',font=tiny,fill=(116,88,54),anchor='mm')
        dd.text((256,365),'ЧАСЫ',font=tiny,fill=(116,88,54),anchor='mm')

    marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
    # tiny grain-following handling scratches; subdued so the game camera reads broad shapes
    for _ in range(70 if t<2 else 4 if t==2 else 15):
        x=int(rng.uniform(6,500));y=int(rng.uniform(6,500))
        l=int(rng.uniform(3,42 if t<3 else 14)); off=int(rng.uniform(-2,3))
        d.line((x,y,min(511,x+l),y+off),fill=(181,141,96,int(rng.uniform(10,34))),width=1)
    im=Image.alpha_composite(im,marks).convert('RGB')
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    S[oy:oy+N,ox:ox+N,0]=metallic
    S[oy:oy+N,ox:ox+N,3]=rough
Image.fromarray(A).save(out/'ClockAlbedo.png')
Image.fromarray(S).save(out/'ClockSurface.png')

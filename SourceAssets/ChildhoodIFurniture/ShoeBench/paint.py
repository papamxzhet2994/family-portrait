"""Generate original, directionally painted wood albedo and metallic/smoothness atlas."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(882733)
Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3), np.uint8)
S=np.zeros((N*2,N*2,4), np.uint8)
def noise(sx,sy):
    arr=np.uint8(rng.random((sy,sx))*255)
    return np.asarray(Image.fromarray(arr).resize((N,N), Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(119,80,49), (82,53,32), (135,96,59), (88,59,39)]):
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
    if t==2:
        # Faded object shadows. No projected lighting or decals.
        tone += 7*np.exp(-((X-.29)/.22)**2-((Y-.48)/.25)**2)
        tone -= 6*np.exp(-((X-.75)/.18)**2-((Y-.56)/.24)**2)
        r=np.sqrt(((X-.22)/.055)**2+((Y-.70)/.14)**2)
        tone -= 3*np.exp(-((r-1)/.11)**2)*(1+noise(10,30))
    rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.80,.62],0,255)
    rough=np.uint8(np.clip(103+28*noise(14,60)+18*wear-13*noise(50,150),65,156))
    metallic=np.zeros((N,N),np.uint8)
    im=Image.fromarray(np.uint8(rgb)).convert('RGBA')
    marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
    # tiny grain-following handling scratches; subdued so the game camera reads broad shapes
    for _ in range(70):
        x=int(rng.uniform(6,500));y=int(rng.uniform(6,500))
        l=int(rng.uniform(3,42 if t<3 else 14)); off=int(rng.uniform(-2,3))
        d.line((x,y,min(511,x+l),y+off),fill=(181,141,96,int(rng.uniform(10,34))),width=1)
    im=Image.alpha_composite(im,marks).convert('RGB')
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    S[oy:oy+N,ox:ox+N,0]=metallic
    S[oy:oy+N,ox:ox+N,3]=rough
Image.fromarray(A).save(out/'WalnutAlbedo.png')
Image.fromarray(S).save(out/'WalnutSurface.png')

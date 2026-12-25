"""Generate original, directionally painted wood/brass albedo and metallic/smoothness atlas."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(916211)
Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3), np.uint8)
S=np.zeros((N*2,N*2,4), np.uint8)
def noise(sx,sy):
    arr=np.uint8(rng.random((sy,sx))*255)
    return np.asarray(Image.fromarray(arr).resize((N,N), Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(193,188,173),(151,149,137),(59,62,58),(51,68,65)]):
    # Fine non-directional plastic stipple, discoloration and hand-wear. Never fake lighting.
    stain=8*noise(4,5)+6*noise(19,31)+4*noise(65,81)
    edge=(np.exp(-np.minimum(X,1-X)*35)+np.exp(-np.minimum(Y,1-Y)*35))
    if t<2:
        tone=stain+2*noise(137,160)+4*edge
        rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.65],0,255)
        rough=np.uint8(np.clip(103+22*noise(14,22)+12*edge,65,152))
        metallic=np.zeros((N,N),np.uint8)
    elif t==2:
        rgb=np.clip(np.array(b)+stain[:,:,None]*[1,.9,.8],0,255)
        rough=np.uint8(np.clip(82+15*noise(31,35),50,125))
        metallic=np.zeros((N,N),np.uint8)
    else:
        # non-lit, desaturated green-blue phosphor face under mildly glossy glass
        rgb=np.clip(np.array(b)+stain[:,:,None]*.32-5*edge[:,:,None],0,255)
        rough=np.uint8(np.clip(214+7*noise(11,14),195,230))
        metallic=np.full((N,N),35,np.uint8)
    im=Image.fromarray(np.uint8(rgb)).convert('RGBA')
    marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
    # tiny grain-following handling scratches; subdued so the game camera reads broad shapes
    for _ in range(20 if t<3 else 8):
        x=int(rng.uniform(6,500));y=int(rng.uniform(6,500))
        l=int(rng.uniform(3,42 if t<3 else 14)); off=int(rng.uniform(-2,3))
        d.line((x,y,min(511,x+l),y+off),fill=(218,210,195,int(rng.uniform(5,14))),width=1)
    im=Image.alpha_composite(im,marks).convert('RGB')
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    S[oy:oy+N,ox:ox+N,0]=metallic
    S[oy:oy+N,ox:ox+N,3]=rough
Image.fromarray(A).save(out/'MonitorAlbedo.png')
Image.fromarray(S).save(out/'MonitorSurface.png')

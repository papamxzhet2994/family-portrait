"""Generate original, directionally painted wood/brass albedo and metallic/smoothness atlas."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(916561)
Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3), np.uint8)
S=np.zeros((N*2,N*2,4), np.uint8)
def noise(sx,sy):
    arr=np.uint8(rng.random((sy,sx))*255)
    return np.asarray(Image.fromarray(arr).resize((N,N), Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(143,106,65),(90,67,43),(154,170,155),(173,134,85)]):
    if t!=2:
        # Fine split-willow longitudinal pores, uneven golden straw dye and worn highlights.
        warp=Y+noise(4,21)*.04+noise(9,65)*.012
        fine=np.interp((warp%1).ravel(),np.linspace(0,1,280),rng.normal(0,1,280)).reshape(N,N)
        tone=10*noise(6,140)+8*noise(13,28)+3*fine+4*noise(70,170)
        wear=np.exp(-np.minimum(Y,1-Y)*45)*6
        rgb=np.clip(np.array(b)+(tone+wear)[:,:,None]*[1,.9,.72],0,255)
        rough=np.uint8(np.clip(82+20*noise(25,60),52,121))
        metallic=np.zeros((N,N),np.uint8)
    else:
        med=noise(38,42);large=noise(7,8)
        warp=np.sin(2*np.pi*(X*110+.20*med+.09*large))
        weft=np.sin(2*np.pi*(Y*107+.18*med))
        weave=(warp*.6+weft*.5+warp*weft*.33)
        tone=large*13+med*7+noise(90,110)*4+weave*4
        # faded woven cloth stripes, low contrast like the old pale green insert.
        tone+=4*np.cos(2*np.pi*(X*7+.02*med))
        rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.8],0,255)
        rough=np.uint8(np.clip(45+12*noise(19,22),22,64))
        metallic=np.zeros((N,N),np.uint8)
    im=Image.fromarray(np.uint8(rgb)).convert('RGBA')
    marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
    # tiny grain-following handling scratches; subdued so the game camera reads broad shapes
    for _ in range(30 if t!=2 else 15):
        x=int(rng.uniform(6,500));y=int(rng.uniform(6,500))
        l=int(rng.uniform(3,42 if t<3 else 14)); off=int(rng.uniform(-2,3))
        d.line((x,y,min(511,x+l),y+off),fill=(193,163,111,int(rng.uniform(6,25))),width=1)
    im=Image.alpha_composite(im,marks).convert('RGB')
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    S[oy:oy+N,ox:ox+N,0]=metallic
    S[oy:oy+N,ox:ox+N,3]=rough
Image.fromarray(A).save(out/'HamperAlbedo.png')
Image.fromarray(S).save(out/'HamperSurface.png')

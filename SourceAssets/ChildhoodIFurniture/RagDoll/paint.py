"""Generate original, directionally painted wood/brass albedo and metallic/smoothness atlas."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(916265)
Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3), np.uint8)
S=np.zeros((N*2,N*2,4), np.uint8)
def noise(sx,sy):
    arr=np.uint8(rng.random((sy,sx))*255)
    return np.asarray(Image.fromarray(arr).resize((N,N), Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(95,122,126),(188,165,128),(104,72,48),(130,69,55)]):
    # Short-woven brushed cotton fibres and visible wear. Different dye, same tactile textile.
    med=noise(38,42);large=noise(6,7)
    warp=np.sin(2*np.pi*(X*110+.20*med+.09*large))
    weft=np.sin(2*np.pi*(Y*107+.18*med))
    weave=(warp*.6+weft*.5+warp*weft*.33)
    stain=large*18+med*9+noise(90,110)*5+weave*4
    wear=np.exp(-((X-.62)/.33)**2-((Y-.28)/.25)**2)
    if t<4:
        tone=stain+wear*9+3*noise(135,148)
        if t==0:
            # Faded cotton dress with restrained low-contrast checked weave.
            check=.5*np.cos(2*np.pi*(X*10+.04*med))+.5*np.cos(2*np.pi*(Y*10+.04*med))
            tone+=check*4
        rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.65],0,255)
        rough=np.uint8(np.clip(38+12*noise(19,22),20,60))
        metallic=np.zeros((N,N),np.uint8)
    else:
        rgb=np.clip(np.array(b)+stain[:,:,None]*.32,0,255)
        rough=np.uint8(np.clip(87+16*noise(17,21),52,120))
        metallic=np.zeros((N,N),np.uint8)
    im=Image.fromarray(np.uint8(rgb)).convert('RGBA')
    marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
    # tiny grain-following handling scratches; subdued so the game camera reads broad shapes
    for _ in range(20 if t<3 else 8):
        x=int(rng.uniform(6,500));y=int(rng.uniform(6,500))
        l=int(rng.uniform(3,42 if t<3 else 14)); off=int(rng.uniform(-2,3))
        d.line((x,y,min(511,x+l),y+off),fill=(184,165,134,int(rng.uniform(5,14))),width=1)
    im=Image.alpha_composite(im,marks).convert('RGB')
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    S[oy:oy+N,ox:ox+N,0]=metallic
    S[oy:oy+N,ox:ox+N,3]=rough
Image.fromarray(A).save(out/'DollAlbedo.png')
Image.fromarray(S).save(out/'DollSurface.png')

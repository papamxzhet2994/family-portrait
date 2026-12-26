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
for t,b in enumerate([(153,124,87),(118,92,60),(127,99,63),(161,133,96)]):
    # Fine card fibres plus subtle pressure lines, compressed kraft edges and faded tape.
    large=noise(7,8);med=noise(24,38);fine=noise(130,180)
    paper=large*13+med*9+fine*4+noise(90,240)*3
    if t==1:
        paper += 6*np.cos(2*np.pi*(X*36+.05*med))
    elif t!=2:
        # broad storage scuffs and diagonal folding stress marks, no label/sticker graphics
        for cx,cy in [(.2,.65),(.76,.19)]:
            paper-=5*np.exp(-((X-cx)/.17)**2-((Y-cy)/.13)**2)
        diag=np.abs(Y-.25-.34*X-.018*large)
        paper-=5*np.exp(-(diag/.011)**2)*np.exp(-((X-.35)/.29)**2)
    else:
        paper+=3*noise(38,10)
    rgb=np.clip(np.array(b)+paper[:,:,None]*[1,.9,.76],0,255)
    rough=np.uint8(np.clip((118 if t==2 else 54)+14*noise(19,31),34,122))
    metallic=np.zeros((N,N),np.uint8)
    im=Image.fromarray(np.uint8(rgb)).convert('RGBA')
    marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
    # tiny grain-following handling scratches; subdued so the game camera reads broad shapes
    for _ in range(30 if t!=2 else 12):
        x=int(rng.uniform(6,500));y=int(rng.uniform(6,500))
        l=int(rng.uniform(3,42 if t<3 else 14)); off=int(rng.uniform(-2,3))
        d.line((x,y,min(511,x+l),y+off),fill=(193,163,111,int(rng.uniform(5,22))),width=1)
    im=Image.alpha_composite(im,marks).convert('RGB')
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    S[oy:oy+N,ox:ox+N,0]=metallic
    S[oy:oy+N,ox:ox+N,3]=rough
Image.fromarray(A).save(out/'CardboardAlbedo.png')
Image.fromarray(S).save(out/'CardboardSurface.png')

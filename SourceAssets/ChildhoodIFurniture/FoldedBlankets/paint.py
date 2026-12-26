"""Original worn wool / cotton textiles, original brown/sage/slate palette."""
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np,sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(625861);Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*2,3),np.uint8);S=np.zeros((N*2,N*2,4),np.uint8);Norm=np.zeros_like(A)
def noise(sx,sy):
    arr=np.uint8(rng.random((sy,sx))*255)
    return np.asarray(Image.fromarray(arr).resize((N,N), Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(132,95,66),(130,145,116),(113,132,142),(164,147,118)]):
    large=noise(6,7);med=noise(38,42);small=noise(120,147)
    warp=np.sin(2*np.pi*(X*(90 if t==0 else 112)+.19*med+.09*large))
    weft=np.sin(2*np.pi*(Y*(102 if t==0 else 117)+.17*med))
    weave=(warp*.57+weft*.52+warp*weft*.26)
    tone=large*13+med*7+small*5+weave*4
    if t==0: # coarse wool, faded subtle vertical stripe
        tone+=4*np.cos(2*np.pi*(X*13+.08*med))
    elif t==1: # muted sage cotton checked weave
        stripe=(np.exp(-((np.sin(np.pi*(X*7+.02*med)))/.20)**2)+np.exp(-((np.sin(np.pi*(Y*8+.02*med)))/.20)**2))
        tone+=stripe*8-4
    elif t==2: # slate blue blanket with broad, aged blue/cream plaid
        sx=np.exp(-((np.sin(np.pi*(X*5+.015*med)))/.12)**2)
        sy=np.exp(-((np.sin(np.pi*(Y*5+.015*med)))/.12)**2)
        thin=np.exp(-((np.sin(np.pi*(X*5+.18+.015*med)))/.08)**2)+np.exp(-((np.sin(np.pi*(Y*5+.18+.015*med)))/.08)**2)
        tone+=(sx+sy)*15+thin*8-4
    wear=np.exp(-((X-.62)/.33)**2-((Y-.28)/.25)**2)
    tone+=wear*8
    rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.9,.72],0,255)
    rough=np.uint8(np.clip((35 if t==0 else 47)+13*noise(19,22),22,64))
    h=weave*.14+small*.023
    dy,dx=np.gradient(h);v=np.stack([-dx*2.7,dy*2.7,np.ones_like(h)],axis=-1);v/=np.linalg.norm(v,axis=-1,keepdims=True)
    ox=t%2*N;oy=t//2*N
    A[oy:oy+N,ox:ox+N]=np.uint8(rgb);S[oy:oy+N,ox:ox+N,3]=rough;Norm[oy:oy+N,ox:ox+N]=np.uint8((v*.5+.5)*255)
Image.fromarray(A).save(out/'BlanketAlbedo.png')
Image.fromarray(S).save(out/'BlanketSurface.png')
Image.fromarray(Norm).save(out/'BlanketNormal.png')

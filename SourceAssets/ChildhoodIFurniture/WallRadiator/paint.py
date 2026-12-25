"""Original 1k aged enamel/cast iron atlas, grayscale metallic R / smoothness A."""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from pathlib import Path
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(41322)
Y,X=np.mgrid[0:N,0:N]/N
def field(w,h): return np.asarray(Image.fromarray((rng.random((h,w))*255).astype('uint8')).resize((N,N),Image.Resampling.BICUBIC),float)/255-.5
A=np.empty((2*N,2*N,3),np.uint8);B=np.zeros((2*N,2*N,4),np.uint8)
for i,(base,metal,smooth) in enumerate([((166,165,148),0,99),((124,123,111),0,87),((124,106,65),192,144),((75,76,71),178,106)]):
    grain=field(117,123);mottled=field(8,19);small=field(47,51)
    tone=17*mottled+12*small+9*grain
    if i<2:
        # cast-iron pits and accumulated dirt, primarily toward lower edges
        tone-=12*np.exp(-Y*10)*(small+.7)
        pitted=np.maximum(0,(grain-.34))*21
        tone-=pitted
    rgb=np.clip(np.array(base)[None,None,:]+tone[:,:,None]*np.array([1,.95,.83]),0,255).astype('uint8')
    im=Image.fromarray(rgb).convert('RGBA'); o=Image.new('RGBA',(N,N),(0,0,0,0)); d=ImageDraw.Draw(o)
    for k in range(110 if i<2 else 45):
        x,y=rng.integers(10,N-12,size=2); dx,dy=rng.integers(-2,4,size=2)
        d.ellipse((x,y,x+abs(dx)+1,y+abs(dy)+1),fill=(59,52,40,int(rng.integers(20,88))))
    for k in range(24):
        x,y=rng.integers(12,N-15,size=2); dx,dy=rng.integers(1,11,size=2)
        d.line((x,y,x+dx//3,y+dy),fill=(204,194,163,int(rng.integers(12,65))),width=1)
    im=Image.alpha_composite(im,o).convert('RGB');oy=(i//2)*N;ox=(i%2)*N
    A[oy:oy+N,ox:ox+N]=np.asarray(im)
    B[oy:oy+N,ox:ox+N,0]=metal
    B[oy:oy+N,ox:ox+N,3]=np.clip(smooth+22*mottled-18*grain,30,210).astype('uint8')
Image.fromarray(A).save(out/'EnamelAlbedo.png')
Image.fromarray(B).save(out/'EnamelSurface.png')

"""Generate the original 1024px upholstery atlas and tangent-space normal map.
Run from this directory: python paint.py <output directory>.
No external textures used. Requires numpy, Pillow.
"""
import numpy as np
from PIL import Image, ImageFilter
import sys
from pathlib import Path
out=Path(sys.argv[1])
rng=np.random.default_rng(11690)
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)
def noise(n,blur=0):
    a=Image.fromarray(np.uint8(rng.integers(10,246,(n,n))),"L").resize((N,N),Image.Resampling.BICUBIC)
    if blur:a=a.filter(ImageFilter.GaussianBlur(blur))
    return np.asarray(a).astype(float)/255-.5
large=noise(6,10); medium=noise(24,2); fine=noise(128); small=noise(256)
base=np.zeros((N*2,N*2,3),float);height=np.zeros((N*2,N*2),float)
for tile in range(4):
    # tile 0 padded sage face, 1 shaded faded side/back, 2 seam braid, 3 worn stained birch frame
    if tile<3:
        # Interleaved warp/weft. Broad uneven patina; use faded moss rather than uniform plastic green.
        period=4.8 if tile!=2 else 3.4
        wx=np.cos(2*np.pi*X/period);wy=np.cos(2*np.pi*Y/(period*1.12));phase=np.cos(np.pi*np.floor(X/period)+np.pi*np.floor(Y/(period*1.12)))
        weave=(wx+wy)*.025 + phase*(wx-wy)*.020
        tint=np.array([[120,130,103],[103,113,91],[86,96,73]][tile],float)
        # Repeated low contrast damask stripe (household sofa upholstery), virtually erased at the centre.
        stripe=.5*np.cos(2*np.pi*(X/83 + .020*np.sin(Y/67)))+.5
        ornament=np.maximum(0,(np.cos(X*2*np.pi/84)+np.cos(Y*2*np.pi/104))*.5)**4
        faded=(.55+.45*np.cos(Y*2*np.pi/N))* .04
        var=large*.14+medium*.09+fine*.05+small*.03+weave + .025*stripe - .024*ornament + faded
        color=tint[None,None,:]*(1+var[...,None]*2.1)
        # patchy desaturation; dust and hand wear not smeared stains
        pat=np.clip(large*.6+medium*.32,0,.24)
        color+=pat[...,None]*np.array([12,10,5])
        h=.055*weave+.0075*small+.006*medium
    else:
        # Wood along X, with long grain, rubbed varnish and a few fine shallow scratches.
        flow=Y+3.1*np.sin(X/170)+1.4*np.sin(X/77)+large*5+medium*1.5
        finegrain=np.sin(flow*.56)*.014+np.sin(flow*1.73)*.012+np.sin(flow*.23)*.022
        var=large*.11+medium*.04+fine*.025+finegrain
        tint=np.array([91,63,42])
        color=tint[None,None,:]*(1+var[...,None]*2.5)
        for k in range(22):
            y=int(rng.integers(4,N-5)); x=int(rng.integers(12,N-45)); length=int(rng.integers(12,75));color[y:y+1,x:x+length]+=rng.uniform(7,24)
        # Small irregular worn parts of the varnish follow the exposed edge, not artificial zebra bands.
        edge=np.minimum.reduce([X,Y,N-1-X,N-1-Y])
        rub=np.exp(-((edge-10)/11)**2)*np.clip(medium+.24+large*.25,0,.7)
        color+=rub[...,None]*np.array([9.,7.,4.])
        for k in range(25):
            ex=int(rng.integers(10,N-10));ey=int(rng.choice([rng.integers(6,28),rng.integers(N-27,N-7)]))
            q=int(rng.integers(2,7));length=int(rng.integers(3,14))
            color[ey:ey+q,ex:min(N,ex+length)]+=rng.uniform(5,14)
        h=finegrain*.08+small*.006+medium*.006
    # OpenGL UV origin bottom-left, PIL array top-left.
    ix=tile%2;iy=1-tile//2
    base[iy*N:(iy+1)*N,ix*N:(ix+1)*N]=np.clip(color,0,255)
    height[iy*N:(iy+1)*N,ix*N:(ix+1)*N]=h
    # Normals never sample adjacent atlas tiles.
    dy,dx=np.gradient(h)
    normal=np.stack([-dx*13,dy*13,np.ones_like(h)],axis=-1)
    normal/=np.maximum(np.linalg.norm(normal,axis=-1,keepdims=True),1e-8)
    if tile==0:normals=np.zeros_like(base)
    normals[iy*N:(iy+1)*N,ix*N:(ix+1)*N]=(normal*.5+.5)*255
Image.fromarray(base.astype('uint8'),'RGB').save(out/'DivanAlbedo.png')
Image.fromarray(np.clip(normals,0,255).astype('uint8'),'RGB').save(out/'DivanNormal.png')

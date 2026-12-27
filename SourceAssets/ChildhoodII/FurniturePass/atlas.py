"""Original 2K atlas: tactile household materials for the Childhood II furniture pass."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
rng=np.random.default_rng(20261226)
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)/N
out=np.zeros((N*2,N*4,3),dtype=np.uint8)
ms=np.zeros((N*2,N*4,4),dtype=np.uint8)
def cloud(s):
    a=Image.fromarray(np.uint8(rng.random((s,s))*255))
    return np.asarray(a.resize((N,N), Image.Resampling.BICUBIC))/255-.5
for i,(base,metal,smooth) in enumerate([
    ((89,58,43),0,.28), ((124,89,61),0,.22),
    ((79,91,79),0,.36), ((100,105,101),.62,.35),
    ((123,101,63),.64,.42), ((49,43,35),0,.15),
    ((158,147,120),0,.30), ((91,74,70),0,.18),
]):
    low,mid,high=cloud(8),cloud(32),cloud(96)
    noise=rng.normal(0,1,(N,N))
    if i in (0,1):
        warp=.023*np.sin(Y*17)+.008*np.sin(Y*39)+low*.028
        q=X+warp
        grain=np.sin(q*205)+.55*np.sin(q*420)+.4*np.sin(q*690)
        lines=np.power(np.maximum(0,np.cos(q*92+np.sin(Y*6)*.8)),18)
        wave=grain*3+lines*-13+low*26+mid*12+noise*1.6
        # A long dark knot; elongated along the direction of the grain.
        r=np.sqrt(((X-.63)*2.8)**2+((Y-.43)*.64)**2)
        wave+=np.sin(r*170)*np.exp(-r*5)*5 - np.exp(-r*24)*20
    elif i in (2,7):
        fibres=np.sin(X*N*np.pi*.76)*np.sin(Y*N*np.pi*.75)
        warp=np.sin(X*N*np.pi*.52)
        wave=fibres*5+warp*2+low*21+mid*7+noise*1.2
        # Faint repetitive woven stripe, not a printed pattern.
        if i==7: wave+=np.cos(X*2*np.pi*7)*2.6
    elif i in (3,4):
        pits=np.maximum(0,high+.11)**2
        wave=low*28+mid*18+noise*2.7-pits*38
        wave+=np.maximum(0,np.sin(Y*590+low*5))**25*5
    elif i==5:
        wave=low*17+mid*7+noise*1.4
    else:
        stain=np.exp(-((X-.7)**2+(Y-.3)**2)*9)
        wave=low*17+mid*6-stain*11+noise*.9
    rgb=np.asarray(base)[None,None,:]+wave[:,:,None]*np.array([1.0,.95,.8])
    # Tile border repeats nearest edge in the mip padding.
    row=1-i//4; col=i%4
    out[row*N:(row+1)*N,col*N:(col+1)*N]=np.uint8(np.clip(rgb,0,255))
    packed=np.zeros((N,N,4),dtype=np.uint8)
    packed[:,:,0]=int(metal*255)
    packed[:,:,3]=np.uint8(np.clip((smooth+low*.06)*255,0,255))
    ms[row*N:(row+1)*N,col*N:(col+1)*N]=packed
dest=Path(__file__).resolve().parents[3]/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms/Detailed'
Image.fromarray(out).save(dest/'FurnitureAtlas.png')
Image.fromarray(ms).save(dest/'FurnitureMetallicSmoothness.png')

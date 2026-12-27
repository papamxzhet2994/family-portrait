"""Original 2K atlas for the bath fixtures, old electronics and service furniture."""
from pathlib import Path
import numpy as np
from PIL import Image
rng=np.random.default_rng(20261227)
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)/N
out=np.zeros((N*2,N*4,3),dtype=np.uint8)
ms=np.zeros((N*2,N*4,4),dtype=np.uint8)
def cloud(s):
    a=Image.fromarray(np.uint8(rng.random((s,s))*255))
    return np.asarray(a.resize((N,N), Image.Resampling.BICUBIC))/255-.5
for i,(base,metal,smooth) in enumerate([
    ((86,101,82),.12,.36), ((149,151,134),0,.61),
    ((56,68,64),.72,.29), ((120,133,126),.80,.52),
    ((111,90,52),.68,.37), ((43,35,33),0,.39),
    ((121,137,127),0,.46), ((57,80,74),.03,.60)
]):
    low,mid,high=cloud(9),cloud(42),cloud(128)
    noise=rng.normal(0,1,(N,N))
    pits=np.maximum(0,(mid+high)*.95-.17)
    if i==0:
        rgb=np.asarray(base)+((low*23+mid*10+noise*.9)[:,:,None])
        chips=(high+mid*.9> .42)
        rgb[ chips ] = np.array([103,65,41])+noise[chips,None]*3
    elif i==1:
        stain=np.exp(-((X-.35)**2+(Y-.72)**2)*13)
        wave=low*18+mid*9+noise*.5-stain*18
        # Sparse dark crazing; not uniform shader noise.
        curve=np.abs(np.sin((X+Y*.37+low*.07)*58))
        wave-=np.maximum(0,.035-curve)*200
        rgb=np.asarray(base)+wave[:,:,None]*np.array([.95,1,.75])
    elif i in (2,3,4):
        wave=low*25+mid*18+noise*1.6-pits*30
        hair=np.maximum(0,np.sin(Y*620+low*4))**28
        wave+=hair*4
        rgb=np.asarray(base)+wave[:,:,None]*np.array([1,.95,.8])
        if i in (2,4):rgb+=pits[:,:,None]*np.array([25,-10,-15])
    elif i==5:
        wave=low*22+mid*9+noise*1.1
        scratches=np.maximum(0,np.sin((X+.045*np.sin(Y*14))*280))**50
        wave+=scratches*5
        rgb=np.asarray(base)+wave[:,:,None]
    elif i==6:
        # Marble veins have soft variable widths and curl rather than stripes.
        u=X+Y*.72+low*.22+mid*.025
        veins=np.exp(-((np.sin(u*19))/.10)**2)
        thin=np.exp(-((np.sin((u+mid*.035)*34))/.045)**2)
        wave=low*27+mid*10-veins*32-thin*11+noise*.55
        rgb=np.asarray(base)+wave[:,:,None]*np.array([1,.95,.88])
    else:
        waves=np.sin(Y*N*np.pi*.47)*.9+np.sin(Y*50+X*3)*1.6
        vignette=1-(((X-.5)**2+(Y-.5)**2)*.9)
        wave=low*8+mid*3+waves+noise*.65
        rgb=np.asarray(base)*vignette[:,:,None]+wave[:,:,None]
    row=1-i//4;col=i%4
    out[row*N:(row+1)*N,col*N:(col+1)*N]=np.uint8(np.clip(rgb,0,255))
    packed=np.zeros((N,N,4),dtype=np.uint8)
    packed[:,:,0]=int(metal*255)
    packed[:,:,3]=np.uint8(np.clip((smooth+low*.08-pits*.08)*255,0,255))
    ms[row*N:(row+1)*N,col*N:(col+1)*N]=packed
dest=Path(__file__).resolve().parents[3]/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms/Detailed'
Image.fromarray(out).save(dest/'BathMediaAtlas.png')
Image.fromarray(ms).save(dest/'BathMediaMetallicSmoothness.png')

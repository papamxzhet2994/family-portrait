"""Paint original kraft paper stock, fluted cut edge and aged paper tape.
Shared closed-carton palette; restrained wear with no fake scene shadows."""
from PIL import Image,ImageFilter
import numpy as np
from pathlib import Path
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(4130);N=512
Y,X=np.mgrid[0:N,0:N].astype(float)
albedo=np.zeros((N*2,N*4,3),np.uint8);surface=np.zeros((N*2,N*4,4),np.uint8)
for i,(color,smooth) in enumerate([((157,125,86),34),((122,96,62),26),((116,89,61),28),((151,120,75),112),
 ((145,115,78),33),((157,125,86),34),((122,96,62),26),((151,120,75),112)]):
    coarse=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)-127
    fine=rng.normal(0,1.8,(N,N))
    paper=(2.0*np.sin(X*1.03+np.sin(Y*.23)*2)+.8*np.sin(Y*.84))*0.6
    if i==2:
        # Fine fluted dark channels in the exposed corrugated layer; upper
        # and lower liner papers form crisp thin tan rims.
        grain=-18*np.maximum(0,np.cos(X*.63))**7*np.sin(np.pi*Y/(N-1))**.45
        grain+=8*np.maximum(0,np.cos(X*.63+np.pi))**3
        grain+=12*(np.exp(-(Y/48)**2)+np.exp(-((Y-N+1)/48)**2))
    elif i==3:
        grain=2*np.sin(X*.048+np.sin(Y*.04))+coarse*.035
        grain-=9*np.exp(-((X-8)/9)**2)+9*np.exp(-((X-N+9)/9)**2)
        grain+=fine*.35
    else:
        # Cardboard long fibers and a few darker stains; quiet overall
        # coloration. Compressed paper at edges and handling rubs.
        grain=paper+coarse*.03+fine*1.35
        if i in (0,4):
            grain+=1.2*np.sin(X*.29+np.sin(Y*.06)*1.5)
            grain-=5*np.exp(-((Y-22)/17)**2)
            # Fine compression crease through the paper fibers, tapering
            # toward the folded lower corners.
            crease=X-(N*.69-0.39*Y)
            weight=np.exp(-((Y-332)/102)**4)
            grain-=5.0*np.exp(-(crease/3.5)**2)*weight
            grain+=2.4*np.exp(-((crease-5)/4.5)**2)*weight
            grain-=4*np.exp(-((X-11)/13)**2)+4*np.exp(-((X-N+12)/13)**2)
    rgb=np.clip(np.array(color)[None,None,:]+grain[:,:,None],0,255).astype(np.uint8)
    sl=np.s_[i//4*N:(i//4+1)*N,i%4*N:(i%4+1)*N]
    albedo[sl]=rgb;surface[sl]=np.stack([np.zeros_like(X),np.full_like(X,255),np.zeros_like(X),np.clip(smooth+grain*.25,0,255)],axis=2).astype(np.uint8)
Image.fromarray(albedo).save(out/'KraftAlbedo.png',optimize=True)
Image.fromarray(surface).resize((1024,512),Image.Resampling.BOX).save(out/'KraftSurface.png',optimize=True)

"""Original seeded aged leather and woven cloth albedo/metal-smoothness atlas."""
from PIL import Image,ImageFilter
import numpy as np
from pathlib import Path
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(411)
N=512
Y,X=np.mgrid[0:N,0:N]
albedo=np.zeros((N*2,N*4,3),np.uint8);surface=np.zeros((N*2,N*4,4),np.uint8)
for i,(color,metal,smooth) in enumerate([
    ((82,80,60),0,100),((99,70,44),0,109),((68,65,48),0,82),
    ((85,104,111),0,72),((156,119,61),190,154),((43,32,25),0,60),
    ((145,122,86),0,76),((113,79,49),0,104)]):
    coarse=np.array(Image.fromarray(rng.integers(10,245,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)-127
    fine=rng.normal(0,2.4,(N,N))
    if i==3:
        # tightly woven blue/grey cloth: thread intersections and faded panel weave
        grain=2*np.sin(X*np.pi/2)+2*np.sin(Y*np.pi/2)+1.2*np.sin((X+Y)*np.pi/2)+.055*coarse
    elif i==4:
        grain=3*np.sin(X*.16+np.sin(Y*.07)*.9)+.07*coarse
    else:
        grain=1.8*np.sin(Y*.63+np.sin(X*.06)*2)+.07*coarse+1.2*np.sin(X*.72)
    edge=np.clip((40-np.minimum.reduce([X,Y,N-1-X,N-1-Y]))/40,0,1)*5
    noise=grain+fine+edge
    rgb=np.clip(np.array(color)[None,None,:]+noise[:,:,None],0,255).astype(np.uint8)
    sl=np.s_[i//4*N:(i//4+1)*N,i%4*N:(i%4+1)*N]
    albedo[sl]=rgb;surface[sl]=np.stack([np.full_like(X,metal),np.full_like(X,255),np.full_like(X,0),np.clip(smooth+grain*.8,0,255)],axis=2).astype(np.uint8)
Image.fromarray(albedo).save(out/'SatchelAlbedo.png')
Image.fromarray(surface).save(out/'SatchelSurface.png')

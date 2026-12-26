"""Original matte aged ivory thermoplastic, charcoal socket liner,
faded ruby rocker and black rubber. Seeded restrained wear."""
from PIL import Image
import numpy as np
from pathlib import Path
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(4118);N=512
Y,X=np.mgrid[0:N,0:N].astype(float)
albedo=np.zeros((N*2,N*4,3),np.uint8);surface=np.zeros((N*2,N*4,4),np.uint8)
for i,(color,metal,smooth) in enumerate([
    ((171,160,132),0,100),((133,123,100),0,68),((70,58,48),0,76),((32,28,25),0,52),
    ((115,45,34),0,102),((48,44,37),0,71),((145,128,87),174,142),((172,160,132),0,90)]):
    coarse=np.array(Image.fromarray(rng.integers(30,225,(16,16),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)-127
    fine=rng.normal(0,1.5,(N,N))
    grain=.035*coarse+fine
    if i==0:
        grain+=2.1*np.sin(X*.16+np.sin(Y*.012)*1.6)
        grain-=3*np.exp(-((X-23)/34)**2)+3*np.exp(-((X-N+23)/34)**2)
    if i==5:grain+=1.2*np.sin(Y*.85+.8*np.sin(X*.08))
    if i==6:grain+=3*np.sin(X*.13)
    rgb=np.clip(np.array(color)[None,None,:]+grain[:,:,None],0,255).astype(np.uint8)
    sl=np.s_[i//4*N:(i//4+1)*N,i%4*N:(i%4+1)*N]
    albedo[sl]=rgb;surface[sl]=np.stack([np.full_like(X,metal),np.full_like(X,255),np.zeros_like(X),np.clip(smooth+grain*.5,0,255)],axis=2).astype(np.uint8)
Image.fromarray(albedo).resize((1024,512),Image.Resampling.LANCZOS).save(out/'StripAlbedo.png',optimize=True)
Image.fromarray(surface).resize((512,256),Image.Resampling.BOX).save(out/'StripSurface.png',optimize=True)

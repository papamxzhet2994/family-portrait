"""Original wrapping-paper, old ribbon, raw cardboard, twine atlas.
Requires numpy/Pillow. No downloaded or stock imagery."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/happy_birthday'
OUT.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(1284)
regions=[
 ('olive wrapping',(89,96,60),0,56),('raw kraft cardboard',(139,106,65),0,43),
 ('faded fold',(105,110,76),0,48),('old rust ribbon',(138,49,37),0,90),
 ('selvedge and underside',(100,38,28),0,68),('paper tag',(205,180,136),0,45),
 ('twine',(143,117,77),0,52),('torn fibres',(174,150,108),0,45)]
al=np.zeros((512,512,3),np.uint8);sm=np.zeros((512,512,4),np.uint8)
W=256;H=128
yy,xx=np.mgrid[:H,:W]
def noise(k):
    return (np.asarray(Image.fromarray(rng.integers(0,255,(k,k*2),np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)-127)/128
for k,(_,rgb,metal,gloss) in enumerate(regions):
    coarse=noise(5);med=noise(16);fine=noise(38);grain=rng.normal(size=(H,W))
    if k in (0,1,2,5,7):
        fiber=(np.sin(xx*1.6+med*2.7)+np.sin(yy*2.1+fine*3.1))*.75
        color=10*coarse+5.4*med+3.1*fine+1.6*grain+fiber
        if k in (0,2):
            # Aged folded paper: rubbed borders, a pair of diffuse tide marks, creases.
            edge=np.minimum.reduce((xx/W,yy/H,1-xx/W,1-yy/H))
            color+=14*np.exp(-((edge-.085)/.025)**2)*(.6+.4*med)-8*np.exp(-(edge/.08)**2)
            rings=(np.sqrt(((xx/W-.28)/.18)**2+((yy/H-.72)/.25)**2))
            color-=7*np.exp(-((rings-1)/.15)**2)*(.65+.35*coarse)
        elif k==1:
            color+=3*np.sin(yy*.7)+2*np.sin(xx*1.1)
        elif k==5:
            edge=np.minimum.reduce((xx/W,yy/H,1-xx/W,1-yy/H))
            color-=21*np.maximum(0,(.12-edge)/.12)
    elif k in (3,4):
        # Slightly lustrous woven fabric, not glossy plastic. Dye lost around edge under abrasion.
        warp=np.sin(2*np.pi*(xx/3.5+.08*med));weft=np.sin(2*np.pi*(yy/4.0+.11*fine))
        wear=6*coarse+5*med+2.5*fine+grain+warp*3.4+weft*3.2
        color=wear+8*np.maximum(0,med+.6*coarse-.53)
    else:
        color=7*coarse+4.4*med+2.4*fine+1.7*grain+np.sin((xx+yy*.9)*1.57)*6
    y=(3-k//2)*H;x=(k%2)*W
    al[y:y+H,x:x+W,:]=np.clip(np.array(rgb)+color[...,None],0,255)
    sm[y:y+H,x:x+W,3]=np.clip(gloss + 7*med+color*.6,0,255)
Image.fromarray(al).save(OUT/'BirthdayAlbedo.png',optimize=True)
Image.fromarray(sm).save(OUT/'BirthdaySurface.png',optimize=True)

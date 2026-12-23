"""Bake the satchel's original fibre, leather and oxidised brass into one 512² mip-safe atlas.
Run with Python, Pillow and numpy (not needed by the game).
"""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
out=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/old_backpack'
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(42)
# Each region uses the whole 256×128 island: two columns, four rows from below.
regions=[
 ('canvas',(99,94,68),0,49),('lid',(129,120,88),0,53),
 ('gusset',(83,82,60),0,45),('webbing',(64,60,44),0,56),
 ('leather',(81,55,41),0,96),('patched twill',(137,88,68),0,48),
 ('hardware',(167,145,95),208,123),('linen',(143,117,82),0,45)]
al=np.zeros((512,512,3),np.uint8); mask=np.zeros((512,512,4),np.uint8)
H,W=128,256
yy,xx=np.mgrid[:H,:W]
def noise(k):
    return (np.asarray(Image.fromarray(rng.integers(0,255,(k,k*2),np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)-127)/128
for idx,(name,col,metal,gloss) in enumerate(regions):
    coarse=noise(5);med=noise(14);fi=rng.standard_normal((H,W))
    warp=np.sin(2*np.pi*(xx/4+.16*med+.09*np.sin(yy/13)))
    weft=np.sin(2*np.pi*(yy/3.5+.09*med))
    weave=warp*(.50+.32*weft)+weft*.39
    if idx in (4,6):
        scratches=np.zeros((H,W))
        for _ in range(50 if idx==6 else 26):
            cx,cy=rng.integers(0,W),rng.integers(0,H)
            for x in range(rng.integers(3,14)):
                scratches[(cy+x//4)%H,(cx+x)%W]+=rng.uniform(1,7)
        fr=5*med+5*coarse+1.8*fi+scratches
        if idx==6:fr-=np.maximum(0,(med-.30))*26
    else:fr=7*coarse+6.6*med+6.2*weave+2.5*fi+(np.sin((xx+yy)*2*np.pi/6)*3.2 if idx==3 else 0)
    y=(3-idx//2)*H;x=(idx%2)*W
    al[y:y+H,x:x+W,:]=np.clip(np.array(col)+fr[...,None],0,255)
    mask[y:y+H,x:x+W,0]=np.clip(metal + (med*12 if idx==6 else 0),0,255)
    mask[y:y+H,x:x+W,3]=np.clip(gloss + .7*fr+4*med,0,255)
Image.fromarray(al).save(out/'SatchelCloth.png',optimize=True)
Image.fromarray(mask).save(out/'SatchelSurface.png',optimize=True)

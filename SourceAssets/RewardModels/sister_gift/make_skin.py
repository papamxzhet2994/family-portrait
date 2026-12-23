"""Original 512-square paint, clay bead, faded wood, textile and paper atlases.
No stock assets; Python with numpy/Pillow. Rebuild before make_bracelet.py.
"""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/sister_gift'
OUT.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(1525)
# Palette is based on the original lilac envelope and alternating olive/ivory/plum beads.
regions=[
 ('envelope',(109,67,86),0,59),('folds',(127,80,99),0,50),
 ('aged letter',(198,176,145),0,43),('pink wood',(99,43,57),0,103),
 ('green ceramic',(70,107,91),0,146),('cream porcelain',(207,176,133),0,126),
 ('terracotta heart',(168,76,61),0,117),('waxed cord',(111,91,62),0,69)]
al=np.zeros((512,512,3),np.uint8);sm=np.zeros((512,512,4),np.uint8)
W=256;H=128
yy,xx=np.mgrid[:H,:W]
def noise(k):
    return (np.asarray(Image.fromarray(rng.integers(0,255,(k,k*2),np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)-127)/128
for k,(_,rgb,_,gloss) in enumerate(regions):
    coarse=noise(5);med=noise(16);fine=noise(38);grain=rng.normal(size=(H,W))
    fiber=(np.sin(xx*1.6+med*2.7)+np.sin(yy*2.1+fine*3.1))*.75
    if k<=2:
        # Broad rings of oxidation along the outside edge, actual fibrous paper inside.
        edge=np.minimum.reduce((xx/W,yy/H,1-xx/W,1-yy/H))
        scar=np.sin(xx*.064+yy*.075+1.5*med)
        # Use actual model-plane UVs: visible side rubbing and age along the physical edge.
        U=(xx+.5)/W;T=1-(yy+.5)/H
        if k<=1:
            outer=np.minimum(np.abs(U-.084),np.abs(U-.925))
            seam=np.minimum(outer,np.abs(T-.165))
            smudge=np.exp(-((U-.19)/.10)**2-((T-.23)/.17)**2)
            scuff=(np.exp(-(seam/.027)**2)*(.72+.28*med))
            creases=5*np.exp(-((U-.56+.07*(T-.55))/.008)**2)-5*np.exp(-((U-.563+.07*(T-.55))/.006)**2)
            wear=scuff*24-12*smudge+creases*np.maximum(0,.35+coarse)
        else:
            corners=sum(np.exp(-((U-a)/.10)**2-((T-b)/.14)**2) for a,b in [(.22,.80),(.82,.83),(.78,.32)])
            fold=(U-.53-.017*np.sin(10*T))
            wear=-22*corners+12*np.exp(-((fold)/.010)**2)-13*np.exp(-((fold-.009)/.008)**2)
        color=12*coarse+7.8*med+3.2*fine+1.6*grain+fiber-12*np.maximum(0,(.09-edge)/.09)*(1+.5*med)+wear+1.2*scar
    elif k==3:
        # The rose-coloured beads were painted by hand over turned wood; some warm grain comes through.
        grain_line=np.sin((xx*.20+yy*.062)+1.7*coarse+med)
        rub=np.maximum(0,med+.6*coarse-.53)*43
        color=10*coarse+5.3*med+2*fine+grain_line*6.4+grain+rub
    elif k in (4,5,6):
        chips=np.maximum(0,med+.6*coarse-.64)*28
        freck=np.maximum(0,2.4*fine+grain*.19-.8)*(-8)
        color=7*coarse+4.5*med+4.9*fine+grain*.7+chips+freck
    else:color=6*coarse+3*med+np.sin((xx+yy*.7)*1.32)*5.5+grain
    y=(3-k//2)*H;x=(k%2)*W
    al[y:y+H,x:x+W,:]=np.clip(np.array(rgb)+color[...,None],0,255)
    sm[y:y+H,x:x+W,3]=np.clip(gloss + 7*med+color*.6,0,255)
    if k==6:
        # Two child-made brush bands, integrated into the fired clay rather than lettering/decals.
        brush=(np.exp(-((yy-55-1.6*np.sin(xx/9))/2.0)**2)+.55*np.exp(-((yy-58-2*np.sin(xx/8))/3.5)**2))*(.5+.5*coarse)
        al[y:y+H,x:x+W,:]=np.clip(al[y:y+H,x:x+W,:]+brush[...,None]*np.array([15,20,17]),0,255)
Image.fromarray(al).save(OUT/'KeepsakeAlbedo.png',optimize=True)
Image.fromarray(sm).save(OUT/'KeepsakeSurface.png',optimize=True)

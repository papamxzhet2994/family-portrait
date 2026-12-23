"""Original 512-square grain, velvet, painted wood and brass atlases (numpy/Pillow)."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/chorus'
OUT.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(3127)
regions=[
 ('varnished walnut',(96,49,29),0,99),('rubbed frame/hair',(70,37,23),0,97),
 ('velvet',(64,38,38),0,39),('terracotta paint',(153,74,54),0,83),
 ('ochre paint',(176,122,68),0,79),('bare birch',(211,177,124),0,88),
 ('brass',(161,137,78),205,135),('faded parchment',(179,150,108),0,47)]
al=np.zeros((512,512,3),np.uint8);sm=np.zeros((512,512,4),np.uint8)
W=256;H=128
yy,xx=np.mgrid[:H,:W]
def noise(k):
    return (np.asarray(Image.fromarray(rng.integers(0,255,(k,k*2),np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)-127)/128
for k,(_,rgb,metal,gloss) in enumerate(regions):
    coarse=noise(5);med=noise(16);fine=noise(38);grain=rng.normal(size=(H,W))
    # Art directed long grain/tiny pores, muted naturally uneven varnish.
    warped=yy+2.6*np.sin(xx/36)+5.0*coarse+.7*med
    bands=np.sin(warped*1.07)*5.5+np.sin(warped*.21)*9.2+np.sin(warped*.49+.2*np.sin(xx*.13))*3.4
    if k in (0,1,3,4,5):
        rub=np.maximum(0,med+.6*coarse-.52)*33
        color=7*coarse+4.2*med+1.6*fine+bands*(1.0 if k<=1 else .27)+grain*1.2+rub
        if k<=1:
            color-=np.maximum(0,np.sin(2.1*warped)-.72)*10
            # Abraded varnish/streaks; the relief rim remains a physical profile.
            color+=7*np.maximum(0,med+.85*coarse-.42)*2
            for _ in range(32):
                a,b=rng.integers(3,W-24),rng.integers(3,H-5);ln=rng.integers(7,22)
                for q in range(ln):
                    color[b+q//8,a+q]+=rng.uniform(4.0,12.0)*(1-q/ln)
        if k in (3,4):color+=.5*bands+5*np.maximum(0,grain-2.0)
    elif k==2:
        color=7*coarse+5*med+2.5*fine+1.8*grain+np.sin(.57*(xx+yy))*1.6
    elif k==6:
        color=9*coarse+4*med+1.9*fine+grain-30*np.maximum(0,med+.7*coarse-.35)
        for _ in range(32):
            x,y=rng.integers(3,W-15),rng.integers(3,H-9);l=rng.integers(3,14)
            color[y,x:x+l]+=rng.integers(2,12)
    else:
        color=12*coarse+5*med+1.2*fine+grain
        edge=np.minimum.reduce((xx/W,yy/H,1-xx/W,1-yy/H))
        color-=21*np.maximum(0,(.12-edge)/.12)
    y=(3-k//2)*H;x=(k%2)*W
    al[y:y+H,x:x+W,:]=np.clip(np.array(rgb)+color[...,None],0,255)
    sm[y:y+H,x:x+W,0]=np.clip(metal + (med*12 if k==6 else 0),0,255)
    sm[y:y+H,x:x+W,3]=np.clip(gloss + 7*med+color*.6,0,255)
# Faint original ink lines of music notation in the existing label. No lettering or new story.
paper=Image.fromarray(al[0:128,256:512,:]);d=ImageDraw.Draw(paper,'RGB')
for j in range(5):d.line((27,40+j*8,228,40+j*8),fill=(137,114,80),width=1)
for x,y,n in [(49,64,1),(82,56,1),(116,72,1),(150,48,1),(182,56,1),(208,40,1)]:
    d.ellipse((x-4,y-2,x+4,y+2),fill=(117,93,67));d.line((x+3,y,x+3,y-17),fill=(119,93,68),width=1)
paper=paper.filter(ImageFilter.GaussianBlur(.35));al[0:128,256:512,:]=np.asarray(paper)
Image.fromarray(al).save(OUT/'ChorusAlbedo.png',optimize=True)
Image.fromarray(sm).save(OUT/'ChorusSurface.png',optimize=True)

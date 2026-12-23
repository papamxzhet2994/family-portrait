"""Original 512-square oak, pile cloth, forged brass and numbered plaque atlas."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageFont
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/resonance'
OUT.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(128)
regions=[
 ('stained oak',(91,65,41),0,100),('dark edge trim',(66,47,31),0,83),
 ('dark velvet',(40,54,49),0,34),('forged brass',(139,109,60),197,119),
 ('polished contact faces',(167,135,78),199,127),('pitch plaque',(123,115,98),177,95),
 ('paper strip',(176,149,106),0,43),('oxidized hardware',(111,99,66),185,106)]
al=np.zeros((512,512,3),np.uint8);sm=np.zeros((512,512,4),np.uint8)
W=256;H=128
yy,xx=np.mgrid[:H,:W]
def noise(k):
    return (np.asarray(Image.fromarray(rng.integers(0,255,(k,k*2),np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)-127)/128
for k,(_,rgb,metal,gloss) in enumerate(regions):
    coarse=noise(5);med=noise(16);fine=noise(38);grain=rng.normal(size=(H,W))
    if k<=1:
        warped=yy+2.6*np.sin(xx/36)+5.0*coarse+.7*med
        bands=np.sin(warped*1.07)*5.5+np.sin(warped*.21)*9.2+np.sin(warped*.49+.2*np.sin(xx*.13))*3.4
        color=7*coarse+4.2*med+1.6*fine+bands+grain*1.1 + np.maximum(0,med+.6*coarse-.5)*17
        color-=np.maximum(0,np.sin(2.1*warped)-.72)*10
        for _ in range(25):
            x,y=rng.integers(3,W-21),rng.integers(3,H-5);ln=rng.integers(6,19)
            for i in range(ln):color[y+i//8,x+i]+=rng.uniform(4.0,12)*(1-i/ln)
    elif k==2:
        color=7*coarse+4.5*med+2.4*fine+1.8*grain+np.sin(.57*(xx+yy))*1.6
    elif k in (3,4,5,7):
        # Warm subtle oxidation, fine parallel ground scratches on the polished surface.
        brush=np.sin((yy+med*.15)*1.57)+.4*np.sin((yy+fine*.4)*2.71)
        tarnish=26*np.maximum(0,med+.7*coarse-.42)*(1.2 if k in (3,7) else .88)
        color=8*coarse+3.1*med+1.8*fine+grain+brush*(1.9 if k in (4,5) else .85)-tarnish
        for _ in range(24):
            x,y=rng.integers(3,W-22),rng.integers(3,H-10);ln=rng.integers(4,21)
            for i in range(ln):
                color[y+i//9,x+i]+=rng.uniform(3,10)*(1-i/ln)
    else:
        color=12*coarse+5*med+1.9*fine+grain
        edge=np.minimum.reduce((xx/W,yy/H,1-xx/W,1-yy/H))
        color-=21*np.maximum(0,(.12-edge)/.12)
    y=(3-k//2)*H;x=(k%2)*W
    al[y:y+H,x:x+W,:]=np.clip(np.array(rgb)+color[...,None],0,255)
    sm[y:y+H,x:x+W,0]=np.clip(metal + (med*12 if metal else 0),0,255)
    sm[y:y+H,x:x+W,3]=np.clip(gloss + 7*med+color*.6,0,255)
# Draw only physical calibration/number markings belonging to existing plaques, no narrative.
# Stroke lettering avoids system-font requirements for reproducible source.
def stroke_text(tile,strokes,ink):
    x=(tile%2)*W;y=(3-tile//2)*H
    im=Image.fromarray(al[y:y+H,x:x+W,:]);d=ImageDraw.Draw(im)
    for p,w in strokes:d.line(p,fill=ink,width=w,joint='curve')
    al[y:y+H,x:x+W,:]=np.asarray(im)
# Pitch plaque 'A 440'. Actual instrument name and A=440 Hz calibration in miniature.
stroke_text(5,[
    ([(47,79),(62,39),(77,79)],4), ([(53,65),(71,65)],3),
    ([(100,38),(91,65),(117,65)],4), ([(109,40),(109,80)],4),
    ([(139,38),(130,65),(156,65)],4), ([(148,40),(148,80)],4),
    ([(179,40),(204,40),(204,78),(179,78),(179,40)],4)],(77,69,55))
# A worn inventory strip with two ruled lines and handwritten numeral.
stroke_text(6,[([(28,92),(228,92)],1), ([(28,30),(228,30)],1),
               ([(39,44),(40,75),(65,45),(66,75)],3), ([(77,46),(90,46),(79,69)],2), ([(73,76),(96,76)],2),
               ([(141,43),(134,57),(134,76),(154,76),(154,43),(141,43)],3),
               ([(166,44),(184,44),(172,76)],3)],(111,86,52))
Image.fromarray(al).save(OUT/'ResonanceAlbedo.png',optimize=True)
Image.fromarray(sm).save(OUT/'ResonanceSurface.png',optimize=True)

"""Original 512-square glaze, cork, paper, fibre and scratch atlas. numpy/Pillow."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from design import uv
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/screaming_inside'
OUT.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(1083)
regions=[
 ('plum glaze',(79,36,55),0,123),('dark ceramic foot',(55,28,40),0,91),
 ('old cork',(86,59,32),0,55),('cork cut and pores',(100,72,41),0,44),
 ('paper neck seal',(189,165,118),0,48),('creased seal back',(147,121,82),0,52),
 ('waxed hemp',(154,120,72),0,58),('woven cloth tail',(173,143,98),0,50)]
al=np.zeros((512,512,3),np.uint8);sm=np.zeros((512,512,4),np.uint8)
W=256;H=128
yy,xx=np.mgrid[:H,:W]
def noise(k):
    return (np.asarray(Image.fromarray(rng.integers(0,255,(k,k*2),np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)-127)/128
for k,(_,rgb,metal,gloss) in enumerate(regions):
    coarse=noise(5);med=noise(16);fine=noise(38);grain=rng.normal(size=(H,W))
    if k<=1:
        # Age and old glaze: patchy ceramic pigment, dusty shoulders and uneven firing.
        T=1-yy/H
        lightness=(11*np.exp(-((T-.77)/.18)**2)-5*np.exp(-((T-.08)/.12)**2)) if k==0 else 0
        color=9*coarse+5.4*med+2.6*fine+grain*.85+lightness
        color+=2.2*np.sin(yy*.49+coarse*2)*np.maximum(0,(T-.48))
        dust=8*np.maximum(0,med+.6*coarse-.45)+4*np.maximum(0,grain-2.2)
        color+=dust
    elif k in (2,3):
        pits=np.maximum(0,med+.8*fine+grain*.09-.51)*34
        color=11*coarse+9*med+5*fine+grain*1.5-pits
        for _ in range(120):
            x,y=rng.integers(3,W-3),rng.integers(2,H-2)
            color[y,x:x+2]-=rng.uniform(8,24)
    elif k in (4,5):
        edge=np.minimum.reduce((xx/W,yy/H,1-xx/W,1-yy/H))
        color=12*coarse+5*med+3.1*fine+grain+np.sin(2.1*xx+fine)*1.5-18*np.maximum(0,(.12-edge)/.12)
    else:
        color=7*coarse+4.4*med+2.4*fine+1.7*grain+np.sin((xx+yy*.9)*1.57)*6
    y=(3-k//2)*H;x=(k%2)*W
    al[y:y+H,x:x+W,:]=np.clip(np.array(rgb)+color[...,None],0,255)
    sm[y:y+H,x:x+W,3]=np.clip(gloss + 7*med+color*.6,0,255)
    if k==0:sm[y:y+H,x:x+W,3]=np.clip(sm[y:y+H,x:x+W,3].astype(float)-dust*2.7,0,255)
# The spiral is not a painted icon: a drawn abrasion follows the same carved 3D shallow
# depression as make_jar.py and changes gloss; irregular broken highlights and powdery edges.
path=[]
for i in range(201):
    u,v=uv(i/200);path.append(((.035+.93*u)*W,(1-(.035+.93*v))*H))
maskhi=Image.new('L',(W*4,H*4));D=ImageDraw.Draw(maskhi);path4=[(p[0]*4,p[1]*4) for p in path]
for i in range(len(path4)-1):
    p,q=path4[i:i+2];wid=8+int(2*np.sin(i*.22)**2)+int(1*np.sin(i*.81))
    D.line([p,q],fill=240,width=wid+2)
wear=np.asarray(maskhi.filter(ImageFilter.GaussianBlur(1.0)).resize((W,H),Image.Resampling.LANCZOS)).astype(float)/255
# Blend rather than replace ceramic tint: exposed scuff is pale muted mauve.
base=al[384:512,:256,:].astype(float);scuff=np.array([171,118,116])
base=base*(1-wear[...,None]*.76)+scuff*(wear[...,None]*.76)
# Dark irregular center of the abrasion suggests a shallow gouge, not a luminous symbol.
inner=Image.new('L',(W*4,H*4));D=ImageDraw.Draw(inner)
for i in range(len(path4)-1):
    if i%29 not in (0,1,2):D.line(path4[i:i+2],fill=180,width=3+(i%7==0))
shade=np.asarray(inner.filter(ImageFilter.GaussianBlur(.6)).resize((W,H),Image.Resampling.LANCZOS)).astype(float)/255
base=base*(1-shade[...,None]*.61)+np.array([83,53,64])*(shade[...,None]*.61)
al[384:512,:256,:]=np.clip(base,0,255)
s=sm[384:512,:256,3].astype(float);sm[384:512,:256,3]=np.clip(s*(1-wear*.55),0,255)
Image.fromarray(al).save(OUT/'ScreamingAlbedo.png',optimize=True)
Image.fromarray(sm).save(OUT/'ScreamingSurface.png',optimize=True)

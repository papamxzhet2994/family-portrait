"""Generate the eight material islands of the split driver atlas; python3, Pillow, numpy."""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw
out=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/broken_speaker'
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(74129)
W,H=128,256
# Each island owns its own constant-metal/roughness base and material-specific weathering.
# No authored light direction or AO in colour, so the object reacts to the actual room.
swatches=[
 ('frame',(88,99,92),.48,.46), ('steel',(149,139,112),.64,.58),
 ('rubber',(51,51,48),.01,.26), ('cone',(89,82,72),.00,.15),
 ('pulp',(170,148,116),.00,.12), ('cap',(64,58,50),.02,.29),
 ('copper',(169,100,62),.65,.55), ('ferrite',(57,54,51),.18,.22)]
color=Image.new('RGB',(512,512)); masks=Image.new('RGBA',(512,512))
def cloud(w,h):
    return np.asarray(Image.fromarray(rng.integers(30,226,(h,w),dtype=np.uint8)).resize((W,H),Image.Resampling.BICUBIC)).astype(float)/255-.50
yy,xx=np.indices((H,W))
for i,(kind,base,metal,smooth) in enumerate(swatches):
    fine=rng.normal(0,1,(H,W)); broad=cloud(5,9); grain=cloud(40,70)
    tint=np.array(base)[None,None,:]+(broad*26+grain*13+fine*2)[:,:,None]
    met=np.zeros((H,W))+metal
    if kind=='frame':
        # Faded warm green-grey enamelling with islands where primer or dull metal is exposed.
        cut=cloud(12,21)*.8+cloud(46,75)*.26+fine*.036
        mix=np.clip((cut-.11)*5.5,0,.85)
        tint=tint*(1-mix[:,:,None])+np.array([132,101,70])[None,None,:]*mix[:,:,None]
        met+=mix*.23
    if kind in ('cone','cap','pulp'):
        fibers=Image.new('L',(W,H),128); d=ImageDraw.Draw(fibers)
        for j in range(3100):
            x,y=rng.integers(0,W),rng.integers(0,H)
            a=rng.uniform(-math.pi,math.pi); length=rng.uniform(1,6) if kind!='cap' else rng.uniform(1,3)
            d.line((x,y,x+math.cos(a)*length,y+math.sin(a)*length),fill=int(rng.integers(85,169)),width=1)
        tint+=(np.asarray(fibers).astype(float)-128)[:,:,None]*.34
    if kind=='rubber':
        tint+=np.sin(xx*.65+yy*.34)[:,:,None]*1.8
    if kind in ('steel','copper'):
        tint+=(np.sin(yy*1.35+np.cos(xx*.05))*.9+fine)[:,:,None]
    tile=Image.fromarray(np.uint8(np.clip(tint,0,255)))
    rough=np.clip(smooth+.12*grain+.07*broad,0,1)
    packed=np.zeros((H,W,4),np.uint8);packed[:,:,0]=np.uint8(255*np.clip(met,0,1));packed[:,:,3]=np.uint8(255*rough)
    loc=((i%4)*W,(1-i//4)*H)
    color.paste(tile,loc);masks.paste(Image.fromarray(packed),loc)
color.save(out/'DriverAlbedo.png',compress_level=9);masks.save(out/'DriverMetalSmooth.png',compress_level=9)

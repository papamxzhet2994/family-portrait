"""Bake the original interlude meshes into ordinary Unity UI textures (no video pixels)."""
import json
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / "Assets/_Game/Floors/ChildhoodII/Resources/FloorTransitions"
D = json.loads((HERE / "InterludeVectors.json").read_text())
W, H, SCALE = 1440, 810, 1.5

def paint(surface, layer, faces=None):
    points = np.asarray(layer["points"], float)
    points[:, 0] *= SCALE
    points[:, 1] = H - points[:, 1] * SCALE
    points[:, 2:] /= 255
    for j,k,l in layer["faces"] if faces is None else faces:
        a,b,c = points[j],points[k],points[l]
        d = (b[0]-a[0])*(c[1]-a[1]) - (b[1]-a[1])*(c[0]-a[0])
        if abs(d)<1e-8: continue
        x0,y0=max(0,math.floor(min(a[0],b[0],c[0]))),max(0,math.floor(min(a[1],b[1],c[1])))
        x1,y1=min(W-1,math.ceil(max(a[0],b[0],c[0]))),min(H-1,math.ceil(max(a[1],b[1],c[1])))
        if x1<x0 or y1<y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5)
        U=((b[0]-X)*(c[1]-Y)-(b[1]-Y)*(c[0]-X))/d
        V=((c[0]-X)*(a[1]-Y)-(c[1]-Y)*(a[0]-X))/d
        Z=1-U-V
        select=(U>=-1e-7)&(V>=-1e-7)&(Z>=-1e-7)
        color=a[2:]*U[select,None]+b[2:]*V[select,None]+c[2:]*Z[select,None]
        color[:,:3]*=color[:,3,None]
        exposed=surface[y0:y1+1,x0:x1+1]
        exposed[select] = color+exposed[select]*(1-color[:,3,None])

def write(surface, filename, crop=None):
    alpha = surface[:,:,3,None]
    np.divide(surface[:,:,:3], alpha, out=surface[:,:,:3], where=alpha>0)
    image=Image.fromarray(np.uint8(np.rint(np.clip(surface,0,1)*255)), "RGBA")
    if crop is not None: image=image.crop(crop)
    image.save(OUT / filename, optimize=True)

stage=np.zeros((H,W,4),np.float32)
paint(stage,D["stage"])
# Only the thought trail sits below the clips, independently of their width.
frame=D["frame"]
below=[face for face in frame["faces"] if all(frame["points"][i][1]<D["movie"][1]-10.2 for i in face)]
paint(stage,frame,below)
write(stage,"InterludeStage.png")

marks=np.zeros((H,W,4),np.float32)
paint(marks,D["map"])
write(marks,"InterludeRoute.png",(504,8,936,93))

# The film has six ratios. A transparent nine-slice outline keeps the corners intact
# and follows the exact fitted picture instead of baking any frame into the decoration.
S=4
mat=Image.new("RGBA",(64*S,64*S))
d=ImageDraw.Draw(mat)
def line(points,color,width):
    d.line([(round(x*S),round(y*S)) for x,y in points],fill=color,width=max(1,round(width*S)),joint="curve")
line([(2,9),(9,2),(55,2),(61,9),(61,55),(55,61),(9,61),(2,55),(2,9)],
     (157,145,123,212),1.25)
line([(4,16),(4,10),(10,4),(48,4)],(116,103,87,165),.55)
line([(60,48),(60,54),(54,60),(20,60)],(116,103,87,165),.55)
mat.resize((64,64),Image.Resampling.LANCZOS).save(OUT / "InterludeFrame.png",optimize=True)

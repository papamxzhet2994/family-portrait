from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/EntryRunner'
rng=np.random.default_rng(198207)
W,H=1024,2048
# Woven upper surface occupies 488 x 2000 region, ratio matching 0.74/3.15.
w,h=488,2000;P=Image.new('RGB',(w,h),(78,54,46));d=ImageDraw.Draw(P)
dark=(83,43,43);maroon=(121,61,57);red=(142,73,61);cream=(161,131,88);ochre=(135,106,65);slate=(71,87,77);brown=(93,64,49)
# Traditional faded burgundy corridor runner: narrow dark selvage, ochre
# longitudinal framing bands as in legacy, restrained stepped motifs.
d.rectangle((12,107,w-13,h-108),fill=dark)
d.rectangle((27,128,w-28,h-129),fill=maroon)
d.rectangle((50,152,w-51,h-153),fill=dark,outline=ochre,width=3)
# Central broad maroon field, two ochre gold woven bands in original stripe positions.
d.rectangle((79,167,w-80,h-168),fill=maroon)
for xc in [int(.1473*w),int(.8527*w)]:
 d.rectangle((xc-8,164,xc+8,h-164),fill=ochre)
 d.line((xc-5,165,xc-5,h-165),fill=cream,width=3)
 d.line((xc+5,165,xc+5,h-165),fill=brown,width=2)
# Repeated traditional stepped diamond chain. Tone stays in maroon, muted
# cream/brown and small dull olive; no pristine neon/modern graphic.
def diamond(cx,cy,rx,ry,col):
 d.polygon([(cx,cy-ry),(cx+rx,cy),(cx,cy+ry),(cx-rx,cy)],fill=col)
def stepped(cx,cy,rx,ry,col):
 # Stylized knotted stepped octagon edges, typical worn woven runners.
 quad=[(0,-1),(.17,-1),(.17,-.80),(.37,-.80),(.37,-.61),(.57,-.61),(.57,-.42),(.76,-.42),(.76,-.20),(1,-.20),(1,0)]
 coords=[]
 for q in range(4):
  for xx,yy in quad[:-1]:
   if q==1:xx,yy=-yy,xx
   elif q==2:xx,yy=-xx,-yy
   elif q==3:xx,yy=yy,-xx
   coords.append((cx+rx*xx,cy+ry*yy))
 d.polygon(coords,fill=col)
def medallion(cx,cy):
 stepped(cx,cy,119,124,dark);stepped(cx,cy,111,116,ochre)
 stepped(cx,cy,103,108,red);stepped(cx,cy,91,96,dark)
 stepped(cx,cy,81,85,cream);stepped(cx,cy,70,73,slate)
 # Distinct geometric eight-petal star instead of a generic target.
 pts=[]
 for j in range(16):
  a=j*pi/8;rr=52 if j%2==0 else 31
  pts.append((cx+rr*sin(a),cy+rr*cos(a)))
 d.polygon(pts,fill=maroon)
 diamond(cx,cy,26,27,cream);diamond(cx,cy,15,16,dark)
 for s in [-1,1]:
  y0=cy+s*99
  d.line([(cx-44,y0),(cx-28,y0),(cx-28,y0+s*10),(cx,y0+s*10),(cx+28,y0+s*10),(cx+28,y0),(cx+44,y0)],fill=brown,width=5)
for cy in [305,580,855,1130,1405,1680]:medallion(w//2,cy)
# A restrained repeating angular border chain, not excessive ornament.
for xc in [40,w-41]:
 for cy in range(153,h-150,69):
  diamond(xc,cy,11,21,ochre);diamond(xc,cy,6,12,maroon)
for cy in [119,h-120]:
 for xc in range(37,w-35,40):
  diamond(xc,cy,12,9,ochre);diamond(xc,cy,7,5,dark)
# Muted faded woven end bands taper into fringe.
for z in [36,56,77,98,h-99,h-78,h-57,h-37]:
 d.line((14,z,w-15,z),fill=brown if z%2 else ochre,width=4)
arr=np.asarray(P).astype(float);yy,xx=np.indices((h,w))
# Worn central walking path with gently irregular pile direction.
broad=np.asarray(Image.fromarray(rng.integers(30,225,(25,9),dtype=np.uint8)).resize((w,h),Image.Resampling.BICUBIC)).astype(float)/255-.5
noise=rng.normal(0,1,(h,w))
center=np.exp(-((xx-w*.52)/(w*.25))**2)
trail=center*(.7+.3*np.sin(yy*.009+np.sin(yy*.002)*2))
weave=(np.sin(xx*2*pi/4.7+np.sin(yy*.031)*.3)*np.sin(yy*2*pi/5.3))
pile=5.5*weave+1.9*noise+11*broad
arr+=pile[...,None]
# sun/traffic fading; old rugs are not clean bright woven banners.
arr+=(trail*8)[...,None]*np.array([.92,.88,.76]);arr-=np.maximum(0,(abs(xx-w/2)/(w/2)-.82)/.18)[...,None]*7
# localized subtle patchy flattening without dramatic stains.
arr+=np.maximum(0,broad-.12)[...,None]*np.array([12,10,7])
top=Image.fromarray(np.uint8(np.clip(arr,0,255)))
base=np.zeros((H,W,3),float);norm=np.zeros_like(base)
# Background swatches: underside, tassel cotton, spare dark binder.
for cell,color in enumerate([(83,66,48),(124,104,77),(91,69,51)]):
 y0=int(H*(1-(cell*.33+.31)));y1=int(H*(1-(cell*.33+.02)));x0=int(.54*W);x1=int(.98*W)
 n=rng.normal(0,1,(y1-y0,x1-x0));gy,gx=np.indices(n.shape)
 thread=np.sin(gx*1.6)*np.sin(gy*1.2)
 lv=3*thread+2*n
 base[y0:y1,x0:x1]=np.asarray(color)+lv[...,None]
 hh=.4*thread+.2*n;dy,dx=np.gradient(hh);q=np.stack((-dx*.18,-dy*.18,np.ones_like(hh)),axis=2);q/=np.linalg.norm(q,axis=2)[...,None];norm[y0:y1,x0:x1]=(q*.5+.5)*255
# Fill padding with nearest reasonable base color and neutral normal before
# inserting top area. Atlas region boundaries leave 12px mip margin.
mask=np.all(base==0,axis=2);base[mask]=(91,65,45);norm[mask]=(128,128,255)
x0=int(.012*W);y0=int(.012*H);x1=int(.488*W);y1=int(.988*H)
base[y0:y1,x0:x1]=np.asarray(top.resize((x1-x0,y1-y0),Image.Resampling.LANCZOS))
hh=.45*weave+.18*noise+.15*broad
dy,dx=np.gradient(hh);q=np.stack((-dx*.20,-dy*.20,np.ones_like(hh)),axis=2);q/=np.linalg.norm(q,axis=2)[...,None]
norm[y0:y1,x0:x1]=np.asarray(Image.fromarray(np.uint8((q*.5+.5)*255)).resize((x1-x0,y1-y0),Image.Resampling.BILINEAR))
Image.fromarray(np.uint8(np.clip(base,0,255))).save(out/'RunnerShell.png')
Image.fromarray(np.uint8(np.clip(norm,0,255))).save(out/'RunnerNormal.png')

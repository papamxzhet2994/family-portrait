from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/AddressBook'
rng=np.random.default_rng(197904)
N=1024
base=np.zeros((N,N,3),float)
y,x=np.indices((N,N));noise=rng.normal(0,1,(N,N))
grain=np.asarray(Image.fromarray(rng.integers(30,225,(32,32),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
for (l,t,r,b),color in [((0,0,650,1024),(184,156,111)),((655,810,1024,1024),(124,63,52)),((655,595,1024,810),(189,171,131)),((655,380,1024,595),(155,132,95)),((655,210,1024,380),(165,112,81)),((655,0,1024,210),(195,176,139))]:
 yy,xx=np.indices((b-t,r-l));light=10*grain[t:b,l:r]+1.8*noise[t:b,l:r]
 if l==655 and t==810:light+=3*np.sin(xx*1.15)*np.sin(yy*1.04)
 if l==655 and t==380:light+=5*np.sin(yy*1.55)
 base[t:b,l:r]=np.asarray(color)+light[...,None]
atlas=Image.fromarray(np.uint8(np.clip(base,0,255)))
# Original plain tan cardboard cover, now labelled as an address book
# with restrained vintage typography. No names, addresses or phone data.
L,T,R,B=26,26,640,998
page=atlas.crop((L,T,R,B)).convert('RGB');w,h=page.size;d=ImageDraw.Draw(page)
fontroot=Path('/usr/share/fonts/truetype/dejavu')
def F(name,size):return ImageFont.truetype(str(fontroot/name),size)
ink=(97,48,42);faded=(135,91,67)
d.rounded_rectangle((24,28,w-25,h-30),radius=13,outline=faded,width=3)
d.rounded_rectangle((37,42,w-38,h-44),radius=9,outline=faded,width=1)
d.text((w/2,375),'АДРЕСНАЯ',font=F('DejaVuSerif-Bold.ttf',63),fill=ink,anchor='mm')
d.text((w/2,452),'КНИЖКА',font=F('DejaVuSerif-Bold.ttf',63),fill=ink,anchor='mm')
d.line((w*.24,495,w*.76,495),fill=faded,width=2)
# Actual cardboard fibers and age, concentrated at edges/corners rather
# than a fake glowing frame. Shallow tactile wear across cover.
arr=np.asarray(page).astype(float);yy,xx=np.indices((h,w))
edge=np.maximum(abs(xx-w/2)/(w/2),abs(yy-h/2)/(h/2))**8
broad=np.asarray(Image.fromarray(rng.integers(30,225,(25,16),dtype=np.uint8)).resize((w,h),Image.Resampling.BICUBIC)).astype(float)/255-.5
weave=np.sin(xx*1.7)*np.sin(yy*1.29)
arr+=broad[...,None]*8+weave[...,None]*1.8
arr-=edge[...,None]*np.array([8,10,12])
page=Image.fromarray(np.uint8(np.clip(arr,0,255)));atlas.paste(page,(L,T))
d=ImageDraw.Draw(atlas)
# Six generic Cyrillic letter group labels, not personal contacts.
for i,ab in enumerate(['А–Г','Д–З','И–Л','М–П','Р–У','Ф–Я']):
 u=.66+(i%3+.06+.88*.5)*.106
 v=.80+(i//3+.07+.86*.5)*.085
 ax=int(u*N);ay=int((1-v)*N)
 d.rounded_rectangle((ax-42,ay-31,ax+42,ay+31),radius=4,fill=(191-i*3,170-i*2,131-i*2),outline=faded,width=2)
 d.text((ax,ay),ab,font=F('DejaVuSans-Bold.ttf',22),fill=ink,anchor='mm')
atlas.save(out/'AddressShell.png')
hh=.13*noise+.23*grain
dy,dx=np.gradient(hh);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(hh)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
Image.fromarray(np.uint8((nor*.5+.5)*255)).save(out/'AddressNormal.png')

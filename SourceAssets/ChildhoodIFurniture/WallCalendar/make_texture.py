"""Generate paper design using the project's existing approved portrait print.
The original legacy 4x7 grid did not specify a year or month; the new grid
uses a generic 28-day February starting Monday, with no year or story date.
"""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageEnhance,ImageOps
root=Path.cwd()
out=root/'Assets/_Game/Resources/ChildhoodIFurniture/WallCalendar'
src=root/'Assets/_Game/Resources/RewardModels/family_portrait/FamilyPrint.png'
rng=np.random.default_rng(197502)
N=1024
base=np.zeros((N,N,3),float)
y,x=np.indices((N,N))
noise=rng.normal(0,1,(N,N))
grain=np.asarray(Image.fromarray(rng.integers(30,225,(32,32),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
for (l,t,r,b),color in [((0,0,655,1024),(199,184,147)),((655,768,1024,1024),(130,101,70)),((655,512,1024,768),(182,168,132)),((655,256,1024,512),(94,83,67)),((655,0,1024,256),(131,112,72))]:
 light=10*grain[t:b,l:r]+1.8*noise[t:b,l:r]
 base[t:b,l:r]=np.asarray(color)+light[...,None]
atlas=Image.fromarray(np.uint8(np.clip(base,0,255)))
# Main UV region spans x=25..640 and image y=25..998. A period household
# design with restrained maroon/charcoal ink and original family portrait.
L,T,R,B=26,26,640,998
page=atlas.crop((L,T,R,B)).convert('RGB');w,h=page.size
pd=ImageDraw.Draw(page)
fontroot=Path('/usr/share/fonts/truetype/dejavu')
def F(name,size):return ImageFont.truetype(str(fontroot/name),size)
title=F('DejaVuSerif-Bold.ttf',27);month=F('DejaVuSerif-Bold.ttf',53)
weekday=F('DejaVuSans-Bold.ttf',21);num=F('DejaVuSerif.ttf',33)
ink=(71,61,49);maroon=(112,57,48);rule=(140,121,94)
# Original modern family print, preserved all four faces/arrangement. Fit
# it without new artwork or adding an unrelated photo to family narrative.
p=Image.open(src).convert('RGB');p=ImageEnhance.Color(p).enhance(.58)
p=ImageEnhance.Contrast(p).enhance(.86)
maxw=w-52;maxh=373
p.thumbnail((maxw,maxh),Image.Resampling.LANCZOS)
if p.width<maxw:
 s=min(maxw/p.width,maxh/p.height);p=p.resize((round(p.width*s),round(p.height*s)),Image.Resampling.LANCZOS)
ox=(w-p.width)//2;oy=82
pd.rectangle((ox-5,oy-5,ox+p.width+4,oy+p.height+4),outline=rule,width=2)
page.paste(p,(ox,oy))
pd=ImageDraw.Draw(page)
pd.text((w/2,36),'СЕМЕЙНЫЙ КАЛЕНДАРЬ',fill=ink,font=title,anchor='mm')
pd.line((30,68,w-30,68),fill=rule,width=2)
# Month + weekday rows, actual 28-day grid. Saturdays and Sundays muted
# red, standard Russian abbreviations, with Monday first.
pd.line((26,470,w-26,470),fill=rule,width=2)
pd.text((w/2,514),'ФЕВРАЛЬ',fill=maroon,font=month,anchor='mm')
pd.line((32,552,w-32,552),fill=rule,width=2)
gx0,gx1=28,w-28;gy0,gy1=605,h-45
cw=(gx1-gx0)/7;rh=(gy1-gy0)/4
for i,day in enumerate(['ПН','ВТ','СР','ЧТ','ПТ','СБ','ВС']):
 xx=gx0+(i+.5)*cw
 pd.text((xx,581),day,fill=maroon if i>=5 else ink,font=weekday,anchor='mm')
for j in range(5):pd.line((gx0,gy0+j*rh,gx1,gy0+j*rh),fill=rule,width=1)
for i in range(8):pd.line((gx0+i*cw,gy0,gx0+i*cw,gy1),fill=rule,width=1)
for n in range(1,29):
 col=(n-1)%7;row=(n-1)//7
 pd.text((gx0+(col+.5)*cw,gy0+(row+.5)*rh),str(n),font=num,fill=maroon if col>=5 else ink,anchor='mm')
# Soft localized age and edge wear after printing; do not obscure numbers.
arr=np.asarray(page).astype(float);yy,xx=np.indices((h,w))
edge=np.maximum(abs(xx-w/2)/(w/2),abs(yy-h/2)/(h/2))**9
mottle=np.asarray(Image.fromarray(rng.integers(0,255,(25,25),dtype=np.uint8)).resize((w,h),Image.Resampling.BICUBIC)).astype(float)/255-.5
arr-=edge[...,None]*np.array([6,8,11]);arr+=mottle[...,None]*4
page=Image.fromarray(np.uint8(np.clip(arr,0,255)))
atlas.paste(page,(L,T));atlas.save(out/'CalendarShell.png')
# Shallow paper grain normal, no baked shadows/highlights in albedo.
hh=.12*noise+.22*grain
dy,dx=np.gradient(hh);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(hh)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
Image.fromarray(np.uint8((nor*.5+.5)*255)).save(out/'CalendarNormal.png')

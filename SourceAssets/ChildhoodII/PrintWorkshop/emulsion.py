"""Оригинальные отпечатки на фотобумаге. Свойства эмульсии и зерна задаются здесь."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import uuid
import re
game=Path(__file__).resolve().parents[3]/'Assets/_Game'
out=game/'Art/Environment/ChildhoodII/PrintWorkshop'
out.mkdir(exist_ok=True)
sets=game/'Floors/ChildhoodII/SetDressing'
rnd=np.random.default_rng(763111)
contact=Image.new('RGB',(1024,1024),(63,58,51))
y,x=np.indices((512,512))

def silhouette(d,u,v,r,k):
    d.ellipse((u-r,v-r*1.16,u+r,v+r*1.2),k)
    d.rectangle((u-r*.35,v+r*.8,u+r*.35,v+r*1.65),k)
    d.ellipse((u-1.83*r,v+1.25*r,u+1.83*r,v+3*r),k)
    d.polygon([(u-1.83*r,v+2*r),(u+1.83*r,v+2*r),(u+2.34*r,540),(u-2.34*r,540)],k)

for i in range(4):
    p=Image.new('L',(512,512),86)
    d=ImageDraw.Draw(p)
    for j in range(11):
        d.line((0,235+23*j,512,235+23*j),56,2)
    d.rectangle((54,31,461,296),28)
    for j in range(3):
        for k in range(2):
            u,v=71+j*129,46+k*117
            d.rectangle((u,v,u+115,v+102),210-23*k+7*j)
    for j in range(9):
        x1=j*10
        d.polygon([(x1,0),(x1+18,0),(x1+56,390),(x1+42,403)],36+9*(j%3))
        d.polygon([(512-x1,0),(494-x1,0),(456-x1,390),(470-x1,403)],36+9*(j%3))
    if i==0:
        silhouette(d,180,167,61,24)
        silhouette(d,336,139,65,41)
        silhouette(d,282,312,48,100)
    elif i==1:
        d.rectangle((168,0,350,489),27)
        d.polygon([(168,4),(288,64),(288,460),(168,489)],139)
        for t in (64,265):
            d.rectangle((188,t,270,t+156),98,7)
        d.ellipse((260,242,280,262),245)
        silhouette(d,325,248,26,123)
    elif i==2:
        for xx in (146,365):
            d.rectangle((xx,179,xx+16,454),18)
            d.ellipse((xx-12,156,xx+28,196),36)
        for xx in range(174,363,28): d.rectangle((xx,248,xx+7,419),33)
        d.rectangle((151,226,370,254),22)
        d.rectangle((137,340,393,397),216)
        d.ellipse((147,314,285,354),174)
        d.rectangle((138,397,393,414),17)
    else:
        silhouette(d,253,218,87,29)
        for a,b in [(206,226),(302,224)]:
            d.ellipse((a-6,b-4,a+6,b+4),180)
        d.line((90,393,428,154),125,6)
        d.line((120,399,407,133),74,2)
    base=np.array(p.filter(ImageFilter.GaussianBlur(2.6)),dtype=float)
    if i in (0,2): base=252-base
    dist=((x-248)**2+(y-251)**2)/250000
    base=(base*.84+16)*(1-.66*dist)
    rim=(x<37)|(y<32)|(x>475)|(y>449)
    base[rim]=187-48*dist[rim]
    for j in range(6):
        a,b=rnd.integers(30,489,2)
        base+=rnd.uniform(-48,46)*np.exp(-((x-a)**2+(y-b)**2)/rnd.uniform(540,5700))
    for j in range(5):
        a,b=rnd.integers(50,478,2)
        base[b:b+5,a:a+17]-=25
        base[:,a]-=rnd.uniform(-26,33)
    base[465:481,42:191]=95
    base[460:484,65:177:21]=175
    base+=rnd.normal(0,8,(512,512))
    color=base[:,:,None]*np.array([.78,.93,1] if i in (0,2,3) else [1,.89,.73])+np.array([7,5,4])
    contact.paste(Image.fromarray(color.clip(0,255).astype('uint8')),(512*(i%2),512*(i//2)))
target=out/'ContactStrip.png'
contact.save(target)
meta=target.with_name(target.name+'.meta')
if not meta.exists():
    old=(sets/'Silver nitrate contact sheet.png.meta').read_text(encoding='utf-8')
    uid=uuid.uuid5(uuid.NAMESPACE_URL,'FamilyPortrait/PrintWorkshop/'+target.name).hex
    meta.write_text('\n'.join(s.rstrip() for s in re.sub('guid: [0-9a-f]{32}','guid: '+uid,old,count=1).splitlines())+'\n',encoding='utf8')

